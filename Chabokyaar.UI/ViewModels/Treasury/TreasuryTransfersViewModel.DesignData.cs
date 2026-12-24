namespace Chabokyaar.UI.ViewModels.Treasury;
using Chabokyaar.Application.Modules.Treasury.DTOs;
public partial class TreasuryTransfersViewModel { partial void LoadDesignData() { Rows = [new(new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 15_000_000, Guid.NewGuid(), DateTimeOffset.Now, Guid.NewGuid(), "صندوق اصلی", "حساب جاری ملت", "فروشگاه مرکزی")), new(new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 8_000_000, Guid.NewGuid(), DateTimeOffset.Now.AddDays(-2), Guid.NewGuid(), "حساب جاری ملت", "صندوق اصلی", "تأمین‌کننده عطرستان"))]; Loaded = true; } }
