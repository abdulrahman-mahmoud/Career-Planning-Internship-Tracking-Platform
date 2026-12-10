using System.Text;
using CareerPath.Data;

namespace CareerPath.Services;

/// <summary>
/// A broadcast announcement created by an administrator.
/// Stored in SQL Server as AppNotification rows with historyid IS NULL
/// (one row per recipient), grouped by message + send_date_time.
/// </summary>
public class Announcement
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public string Message { get; set; } = "";
    /// <summary>One of: Everyone, Students, Recruiters.</summary>
    public string Audience { get; set; } = "Everyone";
    public DateTimeOffset CreatedAt { get; set; }
    public int AuthorId { get; set; }
    public string AuthorName { get; set; } = "";
}

/// <summary>
/// Database-backed announcement store, replacing the former JSON-file store.
/// A broadcast is written as one AppNotification row per recipient
/// (historyid IS NULL, messagetext = "Title\n\nMessage"); rows sharing the
/// same message and send_date_time form one announcement for edit/delete.
/// </summary>
public class AnnouncementService
{
    public static readonly string[] Audiences = { "Everyone", "Students", "Recruiters" };

    private readonly CareerPathDb _db;

    public AnnouncementService(CareerPathDb db)
    {
        _db = db;
    }

    private static string Encode(string title, string message) => title.Trim() + "\n\n" + message.Trim();

    private static (string Title, string Message) Decode(string text)
    {
        var idx = text.IndexOf("\n\n", StringComparison.Ordinal);
        return idx < 0 ? ("", text) : (text[..idx], text[(idx + 2)..]);
    }

    private static string MakeId(DateTime sent, string message) =>
        Convert.ToBase64String(Encoding.UTF8.GetBytes(sent.ToString("o") + "|" + message));

    private static (DateTime Sent, string Message) ParseId(string id)
    {
        var raw = Encoding.UTF8.GetString(Convert.FromBase64String(id));
        var idx = raw.IndexOf('|');
        return (DateTime.Parse(raw[..idx]), raw[(idx + 1)..]);
    }

    public Task<List<Announcement>> GetAllAsync()
    {
        var groups = new Dictionary<string, (DateTime Sent, string Message, HashSet<string> Roles)>();
        var order = new List<string>();
        foreach (var row in _db.GetBroadcastNotifications())
        {
            string message = (string)row.messagetext;
            var sent = (DateTime)row.send_date_time;
            var key = sent.Ticks + "|" + message;
            if (!groups.TryGetValue(key, out var g))
            {
                g = (sent, message, new HashSet<string>());
                groups[key] = g;
                order.Add(key);
            }
            g.Roles.Add((string)row.role);
        }

        var result = new List<Announcement>();
        foreach (var key in order)
        {
            var (sent, message, roles) = groups[key];
            var (title, body) = Decode(message);
            string audience = roles.Contains("Student") && roles.Contains("CompanyRep") ? "Everyone"
                : roles.Contains("Student") ? "Students"
                : roles.Contains("CompanyRep") ? "Recruiters" : "Everyone";
            result.Add(new Announcement
            {
                Id = MakeId(sent, message),
                Title = title,
                Message = body,
                Audience = audience,
                CreatedAt = new DateTimeOffset(sent),
                AuthorId = 0,
                AuthorName = ""
            });
        }
        return Task.FromResult(result.OrderByDescending(a => a.CreatedAt).ToList());
    }

    /// <summary>Announcements visible to a role: Everyone plus the role's own audience.</summary>
    public async Task<List<Announcement>> GetForRoleAsync(string role)
    {
        var ownAudience = role == "Student" ? "Students" : role == "CompanyRep" ? "Recruiters" : null;
        var all = await GetAllAsync();
        return all.Where(a => a.Audience == "Everyone" || a.Audience == ownAudience).ToList();
    }

    public Task<Announcement> CreateAsync(string title, string message, string audience, int authorId, string authorName)
    {
        audience = Audiences.Contains(audience) ? audience : "Everyone";
        var sent = DateTime.Now;
        var text = Encode(title, message);
        foreach (var recipient in _db.GetBroadcastRecipientIds(audience))
        {
            _db.InsertBroadcastNotification((int)recipient.userid, text, sent);
        }
        return Task.FromResult(new Announcement
        {
            Id = MakeId(sent, text),
            Title = title.Trim(),
            Message = message.Trim(),
            Audience = audience,
            CreatedAt = new DateTimeOffset(sent),
            AuthorId = authorId,
            AuthorName = authorName ?? ""
        });
    }

    public Task<bool> UpdateAsync(string id, string title, string message, string audience)
    {
        DateTime sent;
        string oldMessage;
        try { (sent, oldMessage) = ParseId(id); }
        catch { return Task.FromResult(false); }

        audience = Audiences.Contains(audience) ? audience : "Everyone";
        var removed = _db.DeleteBroadcastGroup(oldMessage, sent);
        if (removed == 0) return Task.FromResult(false);

        var text = Encode(title, message);
        foreach (var recipient in _db.GetBroadcastRecipientIds(audience))
        {
            _db.InsertBroadcastNotification((int)recipient.userid, text, sent);
        }
        return Task.FromResult(true);
    }

    public Task<bool> DeleteAsync(string id)
    {
        DateTime sent;
        string message;
        try { (sent, message) = ParseId(id); }
        catch { return Task.FromResult(false); }

        return Task.FromResult(_db.DeleteBroadcastGroup(message, sent) > 0);
    }
}
