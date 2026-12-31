using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using SmartDoor.Web.Data;
using SmartDoor.Web.Hubs;
using SmartDoor.Web.Models;

namespace SmartDoor.Web.Services;

public class AccessService
{
    private readonly ApplicationDbContext _db;
    private readonly AlertService _alerts;
    private readonly IHubContext<SmartDoorHub> _hub;

    public AccessService(ApplicationDbContext db, AlertService alerts, IHubContext<SmartDoorHub> hub)
    {
        _db = db;
        _alerts = alerts;
        _hub = hub;
    }

    public async Task<AccessCheckResponse> EvaluateAndLogAsync(AccessCheckRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.RequestId) || request.RequestId.Length > 80)
        {
            return new AccessCheckResponse
            {
                IsValidationError = true,
                ErrorMessage = "RequestId không hợp lệ (bắt buộc và tối đa 80 ký tự)."
            };
        }

        if (!RfidUidHelper.IsValid(request.CardUid, out var normalizedUid, out var uidError))
        {
            return new AccessCheckResponse
            {
                IsValidationError = true,
                ErrorMessage = uidError
            };
        }

        var door = await _db.Doors.AsNoTracking().FirstOrDefaultAsync(d => d.DoorId == request.DoorId, ct);
        if (door == null)
        {
            return new AccessCheckResponse
            {
                IsValidationError = true,
                ErrorMessage = "Không tìm thấy cửa được yêu cầu."
            };
        }

        var source = string.IsNullOrWhiteSpace(request.Source) ? AccessSource.Simulator : request.Source.Trim();
        var reqId = request.RequestId.Trim();

        // Idempotency check theo Source + DeviceId + RequestId
        var existing = await _db.AccessLogs
            .Include(l => l.User)
            .Include(l => l.Door)
            .FirstOrDefaultAsync(l => l.Source == source && l.DeviceId == request.DeviceId && l.RequestId == reqId, ct);

        if (existing != null)
        {
            if (existing.DoorId != request.DoorId || !string.Equals(existing.CardUidAtScan, normalizedUid, StringComparison.OrdinalIgnoreCase))
            {
                return new AccessCheckResponse
                {
                    IsConflict = true,
                    ErrorMessage = "RequestId đã tồn tại nhưng dữ liệu cửa hoặc UID thẻ không khớp."
                };
            }

            return new AccessCheckResponse
            {
                LogId = existing.LogId,
                RequestId = existing.RequestId,
                Decision = existing.Result,
                Reason = existing.Reason,
                CardUid = existing.CardUidAtScan,
                UserName = existing.User?.FullName,
                UserId = existing.UserId,
                DoorId = existing.DoorId,
                DoorName = existing.Door.Name,
                AccessTimeUtc = existing.AccessTime,
                AccessTimeVn = VietnamTime.Format(existing.AccessTime),
                Simulation = existing.Source == AccessSource.Simulator,
                Actuate = false,
                DuplicateReplayed = true
            };
        }

        var nowUtc = DateTime.UtcNow;
        var decision = AccessResults.Denied;
        var reason = string.Empty;
        int? userId = null;
        string? userName = null;

        // 1. Kiểm tra cửa hoạt động
        if (door.Status != EntityStatus.Active)
        {
            reason = "Cửa đang tạm ngưng kiểm tra quyền.";
        }
        else
        {
            // 2. Tìm thẻ RFID
            var card = await _db.RfidCards
                .Include(c => c.User)
                .FirstOrDefaultAsync(c => c.CardUid == normalizedUid, ct);

            if (card == null)
            {
                reason = "Thẻ chưa đăng ký trong hệ thống.";
            }
            else
            {
                userId = card.UserId;
                userName = card.User.FullName;

                // 3. Kiểm tra trạng thái thẻ
                if (card.Status == EntityStatus.Locked)
                {
                    reason = "Thẻ RFID đang bị khóa.";
                }
                else if (card.Status == EntityStatus.Revoked)
                {
                    reason = "Thẻ RFID đã bị thu hồi.";
                }
                else if (card.Status != EntityStatus.Active)
                {
                    reason = "Thẻ RFID không ở trạng thái hoạt động.";
                }
                // 4. Kiểm tra trạng thái người dùng
                else if (card.User.Status != EntityStatus.Active)
                {
                    reason = "Tài khoản người dùng đang bị khóa.";
                }
                else
                {
                    // 5. Kiểm tra quyền cửa theo lịch (ValidFrom <= now < ValidTo)
                    var permissions = await _db.AccessPermissions
                        .AsNoTracking()
                        .Where(p => p.UserId == card.UserId && p.DoorId == door.DoorId)
                        .OrderByDescending(p => p.CreatedAtUtc)
                        .ToListAsync(ct);

                    if (permissions.Count == 0)
                    {
                        reason = $"Người dùng không có quyền truy cập tại {door.Name}.";
                    }
                    else
                    {
                        var validPerm = permissions.FirstOrDefault(p =>
                            p.IsActive && p.ValidFrom <= nowUtc && nowUtc < p.ValidTo);

                        if (validPerm != null)
                        {
                            decision = AccessResults.Allowed;
                            reason = $"Thẻ hợp lệ, có quyền truy cập tại {door.Name}.";
                        }
                        else if (permissions.Any(p => p.IsActive && nowUtc < p.ValidFrom))
                        {
                            reason = "Quyền truy cập chưa đến thời gian có hiệu lực.";
                        }
                        else if (permissions.Any(p => p.IsActive && nowUtc >= p.ValidTo))
                        {
                            reason = "Quyền truy cập đã hết hạn.";
                        }
                        else
                        {
                            reason = "Quyền truy cập đã bị thu hồi.";
                        }
                    }
                }
            }
        }

        var log = new AccessLog
        {
            UserId = userId,
            DoorId = door.DoorId,
            DeviceId = request.DeviceId,
            CardUidAtScan = normalizedUid,
            AuthMethod = string.IsNullOrWhiteSpace(request.AuthMethod) ? AuthMethods.Rfid : request.AuthMethod,
            Result = decision,
            Reason = reason,
            Source = source,
            RequestId = reqId,
            AccessTime = nowUtc
        };

        _db.AccessLogs.Add(log);
        await _db.SaveChangesAsync(ct);

        if (decision == AccessResults.Denied)
        {
            await _alerts.CheckConsecutiveDeniedAsync(door.DoorId, source, nowUtc, ct);
        }

        var response = new AccessCheckResponse
        {
            LogId = log.LogId,
            RequestId = log.RequestId,
            Decision = log.Result,
            Reason = log.Reason,
            CardUid = log.CardUidAtScan,
            UserName = userName,
            UserId = userId,
            DoorId = door.DoorId,
            DoorName = door.Name,
            AccessTimeUtc = log.AccessTime,
            AccessTimeVn = VietnamTime.Format(log.AccessTime),
            Simulation = source == AccessSource.Simulator,
            Actuate = false,
            DuplicateReplayed = false
        };

        await _hub.Clients.Group(SmartDoorHub.DashboardGroup).SendAsync("AccessLogged", new
        {
            response.LogId,
            response.RequestId,
            response.Decision,
            response.DecisionText,
            response.Reason,
            response.CardUid,
            UserName = response.UserName ?? "Khách / Thẻ lạ",
            response.DoorId,
            response.DoorName,
            response.AccessTimeVn,
            Source = source,
            SourceText = AccessSource.ToVietnamese(source)
        }, ct);

        return response;
    }

    public async Task<AccessCheckResponse> EvaluatePinAndLogAsync(
        int doorId,
        int? deviceId,
        int? userId,
        string pin,
        string requestId,
        string source,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(requestId) || requestId.Length > 80)
        {
            return new AccessCheckResponse
            {
                IsValidationError = true,
                ErrorMessage = "RequestId không hợp lệ (bắt buộc và tối đa 80 ký tự)."
            };
        }

        var trimmedPin = (pin ?? string.Empty).Trim();
        if (trimmedPin.Length < 4 || trimmedPin.Length > 8 || !trimmedPin.All(char.IsDigit))
        {
            return new AccessCheckResponse
            {
                IsValidationError = true,
                ErrorMessage = "Mã PIN phải gồm 4 đến 8 chữ số."
            };
        }

        var door = await _db.Doors.AsNoTracking().FirstOrDefaultAsync(d => d.DoorId == doorId, ct);
        if (door == null)
        {
            return new AccessCheckResponse
            {
                IsValidationError = true,
                ErrorMessage = "Không tìm thấy cửa được yêu cầu."
            };
        }

        var src = string.IsNullOrWhiteSpace(source) ? AccessSource.Simulator : source.Trim();
        var reqId = requestId.Trim();
        var nowUtc = DateTime.UtcNow;
        var decision = AccessResults.Denied;
        string reason;
        string? userName = null;
        int? resolvedUserId = null;

        if (door.Status != EntityStatus.Active)
        {
            reason = "Cửa đang tạm ngưng kiểm tra quyền.";
        }
        else if (!userId.HasValue || userId.Value <= 0)
        {
            reason = "Chưa chọn người dùng để xác thực PIN.";
        }
        else
        {
            var user = await _db.Users.FirstOrDefaultAsync(u => u.UserId == userId.Value, ct);
            if (user == null)
            {
                reason = "Không tìm thấy người dùng.";
            }
            else
            {
                resolvedUserId = user.UserId;
                userName = user.FullName;

                if (user.Status != EntityStatus.Active)
                {
                    reason = "Tài khoản người dùng đang bị khóa.";
                }
                else if (user.PinLockoutEndUtc.HasValue && user.PinLockoutEndUtc.Value > nowUtc)
                {
                    reason = "Tài khoản đang tạm khóa do nhập sai PIN nhiều lần.";
                }
                else if (string.IsNullOrWhiteSpace(user.PinHash))
                {
                    reason = "Người dùng chưa được cấp mã PIN.";
                }
                else
                {
                    var hasher = new PasswordHasher<User>();
                    var verify = hasher.VerifyHashedPassword(user, user.PinHash, trimmedPin);
                    if (verify == PasswordVerificationResult.Failed)
                    {
                        user.PinFailedCount++;
                        if (user.PinFailedCount >= 5)
                        {
                            user.PinLockoutEndUtc = nowUtc.AddMinutes(5);
                            user.PinFailedCount = 0;
                            reason = "Sai mã PIN quá 5 lần. Đã tạm khóa PIN 5 phút.";
                        }
                        else
                        {
                            reason = $"Mã PIN không đúng (lần {user.PinFailedCount}/5).";
                        }
                    }
                    else
                    {
                        user.PinFailedCount = 0;
                        user.PinLockoutEndUtc = null;

                        var permissions = await _db.AccessPermissions
                            .AsNoTracking()
                            .Where(p => p.UserId == user.UserId && p.DoorId == door.DoorId)
                            .ToListAsync(ct);

                        if (permissions.Count == 0)
                        {
                            reason = $"Người dùng không có quyền truy cập tại {door.Name}.";
                        }
                        else if (permissions.Any(p => p.IsActive && p.ValidFrom <= nowUtc && nowUtc < p.ValidTo))
                        {
                            decision = AccessResults.Allowed;
                            reason = $"Xác thực PIN hợp lệ, có quyền truy cập tại {door.Name}.";
                        }
                        else if (permissions.Any(p => p.IsActive && nowUtc < p.ValidFrom))
                        {
                            reason = "Quyền truy cập chưa đến thời gian có hiệu lực.";
                        }
                        else if (permissions.Any(p => p.IsActive && nowUtc >= p.ValidTo))
                        {
                            reason = "Quyền truy cập đã hết hạn.";
                        }
                        else
                        {
                            reason = "Quyền truy cập đã bị thu hồi.";
                        }
                    }
                }
            }
        }

        var log = new AccessLog
        {
            UserId = resolvedUserId,
            DoorId = door.DoorId,
            DeviceId = deviceId,
            CardUidAtScan = "PIN",
            AuthMethod = AuthMethods.Pin,
            Result = decision,
            Reason = reason,
            Source = src,
            RequestId = reqId,
            AccessTime = nowUtc
        };

        _db.AccessLogs.Add(log);
        await _db.SaveChangesAsync(ct);

        if (decision == AccessResults.Denied)
        {
            await _alerts.CheckConsecutiveDeniedAsync(door.DoorId, src, nowUtc, ct);
        }

        var response = new AccessCheckResponse
        {
            LogId = log.LogId,
            RequestId = log.RequestId,
            Decision = log.Result,
            Reason = log.Reason,
            CardUid = "PIN",
            UserName = userName,
            UserId = resolvedUserId,
            DoorId = door.DoorId,
            DoorName = door.Name,
            AccessTimeUtc = log.AccessTime,
            AccessTimeVn = VietnamTime.Format(log.AccessTime),
            Simulation = src == AccessSource.Simulator,
            Actuate = false
        };

        await _hub.Clients.Group(SmartDoorHub.DashboardGroup).SendAsync("AccessLogged", new
        {
            response.LogId,
            response.RequestId,
            response.Decision,
            response.DecisionText,
            response.Reason,
            response.CardUid,
            UserName = response.UserName ?? "Khách",
            response.DoorId,
            response.DoorName,
            response.AccessTimeVn,
            Source = src,
            SourceText = AccessSource.ToVietnamese(src)
        }, ct);

        return response;
    }
}

