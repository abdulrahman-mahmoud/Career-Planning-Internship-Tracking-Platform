using System.Text.Json;
using System.Threading;

namespace CareerPath.Services;

/// <summary>
/// A broadcast announcement created by an administrator.
/// Stored in Data/announcements.json (not in SQL Server — see README).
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
/// JSON-file backed announcement store. Registered as a singleton so all
/// reads/writes go through one semaphore and cannot corrupt the file.
/// Storage path is fixed to &lt;content-root&gt;/Data/announcements.json —
/// deploy on persistent storage (see README) or announcements are lost
/// when an ephemeral filesystem is reset.
/// </summary>
public class AnnouncementService
{
    public static readonly string[] Audiences = { "Everyone", "Students", "Recruiters" };

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private readonly string _filePath;
    private readonly ILogger<AnnouncementService> _logger;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public AnnouncementService(IHostEnvironment environment, ILogger<AnnouncementService> logger)
    {
        _logger = logger;
        _filePath = Path.Combine(environment.ContentRootPath, "Data", "announcements.json");
    }

    private async Task<List<Announcement>> ReadUnlockedAsync()
    {
        if (!File.Exists(_filePath)) return new List<Announcement>();
        var json = await File.ReadAllTextAsync(_filePath);
        if (string.IsNullOrWhiteSpace(json)) return new List<Announcement>();
        try
        {
            return JsonSerializer.Deserialize<List<Announcement>>(json, JsonOptions) ?? new List<Announcement>();
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "Announcements file is unreadable; treating it as empty.");
            return new List<Announcement>();
        }
    }

    private async Task WriteUnlockedAsync(List<Announcement> announcements)
    {
        var directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
        var json = JsonSerializer.Serialize(announcements, JsonOptions);
        await File.WriteAllTextAsync(_filePath, json);
    }

    public async Task<List<Announcement>> GetAllAsync()
    {
        await _gate.WaitAsync();
        try
        {
            var all = await ReadUnlockedAsync();
            return all.OrderByDescending(a => a.CreatedAt).ToList();
        }
        finally { _gate.Release(); }
    }

    /// <summary>Announcements visible to a role: Everyone plus the role's own audience.</summary>
    public async Task<List<Announcement>> GetForRoleAsync(string role)
    {
        var ownAudience = role == "Student" ? "Students" : role == "CompanyRep" ? "Recruiters" : null;
        var all = await GetAllAsync();
        return all.Where(a => a.Audience == "Everyone" || a.Audience == ownAudience).ToList();
    }

    public async Task<Announcement> CreateAsync(string title, string message, string audience, int authorId, string authorName)
    {
        var announcement = new Announcement
        {
            Id = Guid.NewGuid().ToString("N"),
            Title = title.Trim(),
            Message = message.Trim(),
            Audience = Audiences.Contains(audience) ? audience : "Everyone",
            CreatedAt = DateTimeOffset.UtcNow,
            AuthorId = authorId,
            AuthorName = authorName ?? ""
        };
        await _gate.WaitAsync();
        try
        {
            var all = await ReadUnlockedAsync();
            all.Add(announcement);
            await WriteUnlockedAsync(all);
            return announcement;
        }
        finally { _gate.Release(); }
    }

    public async Task<bool> UpdateAsync(string id, string title, string message, string audience)
    {
        await _gate.WaitAsync();
        try
        {
            var all = await ReadUnlockedAsync();
            var existing = all.FirstOrDefault(a => a.Id == id);
            if (existing == null) return false;
            existing.Title = title.Trim();
            existing.Message = message.Trim();
            existing.Audience = Audiences.Contains(audience) ? audience : "Everyone";
            await WriteUnlockedAsync(all);
            return true;
        }
        finally { _gate.Release(); }
    }

    public async Task<bool> DeleteAsync(string id)
    {
        await _gate.WaitAsync();
        try
        {
            var all = await ReadUnlockedAsync();
            var removed = all.RemoveAll(a => a.Id == id);
            if (removed == 0) return false;
            await WriteUnlockedAsync(all);
            return true;
        }
        finally { _gate.Release(); }
    }
}
