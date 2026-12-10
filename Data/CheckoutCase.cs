namespace SOF3091.Data;

/// <summary>Một dòng trong checkout_cases.json.</summary>
public class CheckoutCase
{
    public string TenCa            { get; set; } = "";
    public string Ten              { get; set; } = "";
    public string Ho               { get; set; } = "";
    public string MaBuuChinh       { get; set; } = "";
    public bool   MongDoiThanhCong { get; set; }
    public string ThongBaoMongDoi  { get; set; } = "";

    public override string ToString() => TenCa;
}
