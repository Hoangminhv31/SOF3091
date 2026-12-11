namespace SOF3091.Data;

/// <summary>Một dòng trong users.json. Tên thuộc tính khớp khóa JSON (không phân biệt hoa/thường).</summary>
public class UserData
{
    public string TenCa           { get; set; } = "";
    public string Username        { get; set; } = "";
    public string Password        { get; set; } = "";
    public bool   ThanhCong       { get; set; }
    public string ThongBaoLoi     { get; set; } = "";
    public bool   TaiKhoanMacDinh { get; set; }

    public override string ToString() => TenCa;
}
