namespace Chabokyaar.UI.ViewModels.Treasury;
using Chabokyaar.Application.Modules.Treasury.DTOs;
public partial class TreasuryReceiptsPaymentsViewModel { partial void LoadDesignData() { Rows = [new(new(Guid.NewGuid(), TreasuryEntryKind.Receipt, Guid.NewGuid(), Guid.NewGuid(), 20_000_000, null, DateTimeOffset.Now, Guid.NewGuid(), "صندوق اصلی", "فروشگاه مرکزی")), new(new(Guid.NewGuid(), TreasuryEntryKind.Payment, Guid.NewGuid(), Guid.NewGuid(), 10_000_000, null, DateTimeOffset.Now.AddDays(-1), Guid.NewGuid(), "حساب جاری ملت", "تأمین‌کننده عطرستان"))]; Loaded = true; } }
