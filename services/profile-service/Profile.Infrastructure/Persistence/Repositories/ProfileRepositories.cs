using Microsoft.EntityFrameworkCore;
using Profile.Application.Interfaces;
using Profile.Domain.Entities;
using Profile.Infrastructure.Persistence.Context;

namespace Profile.Infrastructure.Persistence.Repositories;

// ─── UserProfile Repository ───────────────────────────────────────────────────

public sealed class UserProfileRepository : IUserProfileRepository
{
    private readonly ProfileDbContext _context;
    public UserProfileRepository(ProfileDbContext context) => _context = context;

    public async Task<UserProfile?> GetByUserIdAsync(long userId, CancellationToken ct = default)
        => await _context.UserProfiles
            .FirstOrDefaultAsync(p => p.UserId == userId && p.DeletedAt == null, ct);

    public async Task<UserProfile?> GetByProfileIdAsync(long profileId, CancellationToken ct = default)
        => await _context.UserProfiles
            .FirstOrDefaultAsync(p => p.ProfileId == profileId && p.DeletedAt == null, ct);

    public async Task<UserProfile?> GetByProfileIdWithDetailsAsync(long profileId, CancellationToken ct = default)
        => await _context.UserProfiles
            .Include(p => p.ProfileLinks)
            .Include(p => p.MutedTags)
            .Include(p => p.DataExportRequests)
            .FirstOrDefaultAsync(p => p.ProfileId == profileId && p.DeletedAt == null, ct);

    public async Task AddAsync(UserProfile profile, CancellationToken ct = default)
        => await _context.UserProfiles.AddAsync(profile, ct);

    public async Task<int> SaveChangesAsync(CancellationToken ct = default)
        => await _context.SaveChangesAsync(ct);
}

// ─── MutedTag Repository ──────────────────────────────────────────────────────

public sealed class MutedTagRepository : IMutedTagRepository
{
    private readonly ProfileDbContext _context;
    public MutedTagRepository(ProfileDbContext context) => _context = context;

    public async Task<MutedTag?> GetAsync(long profileId, long semanticTagId, CancellationToken ct = default)
        => await _context.MutedTags
            .FirstOrDefaultAsync(t => t.ProfileId == profileId && t.SemanticTagId == semanticTagId, ct);

    public async Task<List<MutedTag>> GetByProfileIdAsync(long profileId, CancellationToken ct = default)
        => await _context.MutedTags
            .Where(t => t.ProfileId == profileId)
            .ToListAsync(ct);

    public async Task AddAsync(MutedTag mutedTag, CancellationToken ct = default)
        => await _context.MutedTags.AddAsync(mutedTag, ct);

    public void Remove(MutedTag mutedTag)
        => _context.MutedTags.Remove(mutedTag);

    public async Task<int> SaveChangesAsync(CancellationToken ct = default)
        => await _context.SaveChangesAsync(ct);
}

// ─── ProfileLink Repository ───────────────────────────────────────────────────

public sealed class ProfileLinkRepository : IProfileLinkRepository
{
    private readonly ProfileDbContext _context;
    public ProfileLinkRepository(ProfileDbContext context) => _context = context;

    public async Task<List<ProfileLink>> GetByProfileIdAsync(long profileId, CancellationToken ct = default)
        => await _context.ProfileLinks
            .Where(l => l.ProfileId == profileId)
            .OrderBy(l => l.DisplayOrder)
            .ToListAsync(ct);

    public async Task<ProfileLink?> GetByIdAsync(long profileLinkId, CancellationToken ct = default)
        => await _context.ProfileLinks.FindAsync([profileLinkId], ct);

    public async Task<ProfileLink?> GetByProfileAndPlatformAsync(long profileId, string platformName, CancellationToken ct = default)
        => await _context.ProfileLinks
            .FirstOrDefaultAsync(l => l.ProfileId == profileId
                && l.PlatformName == platformName, ct);

    public async Task AddAsync(ProfileLink link, CancellationToken ct = default)
        => await _context.ProfileLinks.AddAsync(link, ct);

    public void RemoveRange(IEnumerable<ProfileLink> links)
        => _context.ProfileLinks.RemoveRange(links);

    public async Task<int> SaveChangesAsync(CancellationToken ct = default)
        => await _context.SaveChangesAsync(ct);
}

// ─── DataExportRequest Repository ─────────────────────────────────────────────

public sealed class DataExportRequestRepository : IDataExportRequestRepository
{
    private readonly ProfileDbContext _context;
    public DataExportRequestRepository(ProfileDbContext context) => _context = context;

    public async Task<DataExportRequest?> GetPendingByProfileIdAsync(long profileId, CancellationToken ct = default)
        => await _context.DataExportRequests
            .FirstOrDefaultAsync(r => r.ProfileId == profileId && r.Status == "PENDING", ct);

    public async Task AddAsync(DataExportRequest request, CancellationToken ct = default)
        => await _context.DataExportRequests.AddAsync(request, ct);

    public async Task<int> SaveChangesAsync(CancellationToken ct = default)
        => await _context.SaveChangesAsync(ct);
}
