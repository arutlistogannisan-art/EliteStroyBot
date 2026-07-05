using EliteStroy.Bot.Data;
using EliteStroy.Bot.Models;
using Microsoft.EntityFrameworkCore;

namespace EliteStroy.Bot.Services;

public sealed class ReportService
{
    private readonly EliteStroyDbContext _db;

    public ReportService(EliteStroyDbContext db)
    {
        _db = db;
    }

    public async Task<UserProfile> UpsertUserAsync(long telegramUserId, string fullName, bool isAdmin, CancellationToken cancellationToken)
    {
        var user = await _db.Users.FirstOrDefaultAsync(x => x.TelegramUserId == telegramUserId, cancellationToken);
        if (user is null)
        {
            user = new UserProfile
            {
                TelegramUserId = telegramUserId,
                FullName = fullName,
                Role = isAdmin ? UserRole.Admin : UserRole.Client
            };
            _db.Users.Add(user);
        }
        else
        {
            user.FullName = fullName;
            if (isAdmin)
            {
                user.Role = UserRole.Admin;
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
        return user;
    }

    public async Task<ConstructionObject> GetOrCreateDemoObjectAsync(long clientTelegramUserId, CancellationToken cancellationToken)
    {
        var existing = await GetClientObjectAsync(clientTelegramUserId, cancellationToken);
        if (existing is not null)
        {
            return existing;
        }

        var obj = new ConstructionObject
        {
            ClientTelegramUserId = clientTelegramUserId,
            Title = "Дом 120 м² — EliteStroy",
            Address = "Краснодар, п. Российский",
            CurrentStage = "Черновая отделка",
            Status = "В работе"
        };

        _db.ConstructionObjects.Add(obj);
        await _db.SaveChangesAsync(cancellationToken);

        var report = new DailyReport
        {
            ConstructionObjectId = obj.Id,
            WorkDate = DateOnly.FromDateTime(DateTime.Today),
            Stage = "Черновая отделка",
            WorkDescription = "Выполнена подготовка стен, начат первый слой шпаклевки, проверены углы и примыкания.",
            NextPlan = "Завтра — шлифовка первого слоя и подготовка поверхности под второй слой."
        };

        _db.DailyReports.Add(report);
        await _db.SaveChangesAsync(cancellationToken);

        return obj;
    }

    public async Task<ConstructionObject?> GetClientObjectAsync(long clientTelegramUserId, CancellationToken cancellationToken)
    {
        return await _db.ConstructionObjects
            .Include(x => x.Reports.OrderByDescending(r => r.WorkDate).ThenByDescending(r => r.Id).Take(5))
            .FirstOrDefaultAsync(x => x.ClientTelegramUserId == clientTelegramUserId, cancellationToken);
    }

    public async Task<IReadOnlyList<ConstructionObject>> GetAllObjectsAsync(CancellationToken cancellationToken)
    {
        return await _db.ConstructionObjects
            .OrderByDescending(x => x.UpdatedAtUtc)
            .Take(20)
            .ToListAsync(cancellationToken);
    }

    public async Task<DailyReport?> GetTodayReportAsync(long clientTelegramUserId, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);

        return await _db.DailyReports
            .Include(x => x.ConstructionObject)
            .Where(x => x.ConstructionObject != null && x.ConstructionObject.ClientTelegramUserId == clientTelegramUserId)
            .Where(x => x.WorkDate == today)
            .OrderByDescending(x => x.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<DailyReport?> GetLatestReportAsync(long clientTelegramUserId, CancellationToken cancellationToken)
    {
        return await _db.DailyReports
            .Include(x => x.ConstructionObject)
            .Where(x => x.ConstructionObject != null && x.ConstructionObject.ClientTelegramUserId == clientTelegramUserId)
            .OrderByDescending(x => x.WorkDate)
            .ThenByDescending(x => x.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<DailyReport> AddReportAsync(
        long clientTelegramUserId,
        string stage,
        string workDescription,
        string nextPlan,
        string? photoFileId,
        CancellationToken cancellationToken)
    {
        var obj = await _db.ConstructionObjects.FirstOrDefaultAsync(x => x.ClientTelegramUserId == clientTelegramUserId, cancellationToken);
        if (obj is null)
        {
            obj = new ConstructionObject
            {
                ClientTelegramUserId = clientTelegramUserId,
                Title = "Объект клиента",
                Address = "Адрес не указан",
                CurrentStage = stage,
                Status = "В работе"
            };
            _db.ConstructionObjects.Add(obj);
            await _db.SaveChangesAsync(cancellationToken);
        }

        obj.CurrentStage = stage;
        obj.UpdatedAtUtc = DateTime.UtcNow;

        var report = new DailyReport
        {
            ConstructionObjectId = obj.Id,
            WorkDate = DateOnly.FromDateTime(DateTime.Today),
            Stage = stage,
            WorkDescription = workDescription,
            NextPlan = nextPlan,
            PhotoFileId = photoFileId
        };

        _db.DailyReports.Add(report);
        await _db.SaveChangesAsync(cancellationToken);
        return report;
    }

    public async Task SetStageAsync(long clientTelegramUserId, string stage, CancellationToken cancellationToken)
    {
        var obj = await _db.ConstructionObjects.FirstOrDefaultAsync(x => x.ClientTelegramUserId == clientTelegramUserId, cancellationToken);
        if (obj is null)
        {
            obj = new ConstructionObject
            {
                ClientTelegramUserId = clientTelegramUserId,
                Title = "Объект клиента",
                Address = "Адрес не указан"
            };
            _db.ConstructionObjects.Add(obj);
        }

        obj.CurrentStage = stage;
        obj.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);
    }
}
