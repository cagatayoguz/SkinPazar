using System.ComponentModel.DataAnnotations;

namespace SkinPazar.Web.Models;

public sealed class TopUpPackage
{
    public int Amount { get; set; }
}

public sealed class DemoCard
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string LastFour { get; set; } = "";
}

public sealed class WalletTopUp
{
    public Guid RequestId { get; set; }
    public string UserId { get; set; } = "";
    public int Amount { get; set; }
    public string CardCode { get; set; } = "";
    public DemoCard Card { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
}

public sealed class TopUpForm
{
    public Guid RequestId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Bir KP paketi seçin.")]
    public int Amount { get; set; }

    [Required(ErrorMessage = "Bir demo kartı seçin.")]
    [StringLength(16)]
    public string CardCode { get; set; } = "";
}

public sealed record WalletPage(decimal Balance, TopUpForm Form, bool TopUpEnabled,
    IReadOnlyList<TopUpPackage> Packages, IReadOnlyList<DemoCard> Cards, IReadOnlyList<WalletTopUp> RecentTopUps);
