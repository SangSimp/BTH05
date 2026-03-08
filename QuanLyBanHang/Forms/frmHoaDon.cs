using QuanLyBanHang.Data;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.EntityFrameworkCore;
using ClosedXML.Excel;

namespace QuanLyBanHang.Forms
{
    public partial class frmHoaDon : Form
    {
        QLBHDbContext context = new QLBHDbContext();
        int id;
        public frmHoaDon()
        {
            InitializeComponent();
        }

        private void frmHoaDon_Load(object sender, EventArgs e)
        {
            dataGridView.AutoGenerateColumns = false;

            var hd = context.HoaDon
                .Include(r => r.NhanVien)
                .Include(r => r.KhachHang)
                .Include(r => r.HoaDon_ChiTiet)
                .AsEnumerable() // Kéo toàn bộ dữ liệu thô về RAM
                .Select(r => new DanhSachHoaDon
                {
                    // Dùng Convert.ToInt32() thay vì (int) để an toàn tuyệt đối
                    ID = Convert.ToInt32(r.ID),
                    NhanVienID = Convert.ToInt32(r.NhanVienID),
                    HoVaTenNhanVien = r.NhanVien?.HoVaTen,
                    KhachHangID = Convert.ToInt32(r.KhachHangID),
                    HoVaTenKhachHang = r.KhachHang?.HoVaTen,
                    NgayLap = r.NgayLap,
                    GhiChuHoaDon = r.GhiChuHoaDon,
                    // Áp dụng Convert.ToInt32 cho các phép tính Sum
                    TongTienHoaDon = r.HoaDon_ChiTiet.Sum(ct => Convert.ToInt32(ct.SoLuongBan) * Convert.ToInt32(ct.DonGiaBan)),
                    XemChiTiet = "Xem chi tiết"
                }).ToList();

            dataGridView.DataSource = hd;
        }

        private void btnLapHoaDon_Click(object sender, EventArgs e)
        {
            using (frmHoaDon_ChiTiet chiTiet = new frmHoaDon_ChiTiet())
            {
                chiTiet.ShowDialog();
            }
        }

        private void btnSua_Click(object sender, EventArgs e)
        {
            id = Convert.ToInt32(dataGridView.CurrentRow.Cells["ID"].Value.ToString());
            using (frmHoaDon_ChiTiet chiTiet = new frmHoaDon_ChiTiet(id))
            {
                chiTiet.ShowDialog();
            }
        }

        private void btnXoa_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("Bạn có chắc chắn muốn xóa hóa đơn này không?", "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                id = Convert.ToInt32(dataGridView.CurrentRow.Cells["ID"].Value.ToString());
                var hd = context.HoaDon.Find(id);
                context.HoaDon.Remove(hd);
                context.SaveChanges();
                frmHoaDon_Load(sender, e);
            }
        }

        private void btnNhap_Click(object sender, EventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog();
            openFileDialog.Title = "Chọn file Excel để nhập Hóa Đơn";
            openFileDialog.Filter = "Excel Files|*.xlsx;*.xls";
            openFileDialog.Multiselect = false;

            if (openFileDialog.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    DataTable table = new DataTable();
                    using (XLWorkbook workbook = new XLWorkbook(openFileDialog.FileName))
                    {
                        IXLWorksheet worksheet = workbook.Worksheet(1);
                        bool firstRow = true;
                        string readRange = "1:1";

                        foreach (IXLRow row in worksheet.RowsUsed())
                        {
                            // Đọc dòng tiêu đề (dòng đầu tiên)
                            if (firstRow)
                            {
                                readRange = string.Format("{0}:{1}", 1, row.LastCellUsed().Address.ColumnNumber);
                                foreach (IXLCell cell in row.Cells(readRange))
                                    table.Columns.Add(cell.Value.ToString().Trim());
                                firstRow = false;
                            }
                            else // Đọc các dòng nội dung
                            {
                                table.Rows.Add();
                                int cellIndex = 0;
                                foreach (IXLCell cell in row.Cells(readRange))
                                {
                                    table.Rows[table.Rows.Count - 1][cellIndex] = cell.Value.ToString();
                                    cellIndex++;
                                }
                            }
                        }

                        if (table.Rows.Count > 0)
                        {
                            foreach (DataRow r in table.Rows)
                            {
                                HoaDon hd = new HoaDon();
                                hd.NhanVienID = Convert.ToInt32(r["NhanVienID"]);
                                hd.KhachHangID = Convert.ToInt32(r["KhachHangID"]);

                                // Xử lý an toàn cho Ngày Lập, phòng trường hợp file Excel sai format ngày tháng
                                DateTime ngayLap;
                                if (DateTime.TryParse(r["NgayLap"].ToString(), out ngayLap))
                                    hd.NgayLap = ngayLap;
                                else
                                    hd.NgayLap = DateTime.Now;

                                hd.GhiChuHoaDon = r["GhiChuHoaDon"]?.ToString();

                                context.HoaDon.Add(hd);
                            }
                            context.SaveChanges();
                            MessageBox.Show("Đã nhập thành công " + table.Rows.Count + " hóa đơn mới.", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);

                            // Reload lại DataGridView sau khi thêm thành công
                            frmHoaDon_Load(sender, e);
                        }
                        else if (firstRow)
                        {
                            MessageBox.Show("Tập tin Excel rỗng.", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Lỗi nhập dữ liệu! Vui lòng đảm bảo file Excel có đúng các cột: NhanVienID, KhachHangID, NgayLap, GhiChuHoaDon và mã ID phải tồn tại trong CSDL.\n\nChi tiết lỗi: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void btnXuat_Click(object sender, EventArgs e)
        {
            SaveFileDialog saveFileDialog = new SaveFileDialog();
            saveFileDialog.Title = "Xuất dữ liệu Hóa Đơn ra tập tin Excel";
            saveFileDialog.Filter = "Tập tin Excel|*.xlsx";
            // Định dạng ngày tháng kiểu dd_MM_yyyy cho tên file an toàn hơn
            saveFileDialog.FileName = "HoaDon_" + DateTime.Now.ToString("dd_MM_yyyy") + ".xlsx";

            if (saveFileDialog.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    DataTable table = new DataTable();
                    // Khởi tạo các cột giống với giao diện danh sách hóa đơn
                    table.Columns.AddRange(new DataColumn[] {
                new DataColumn("ID", typeof(int)),
                new DataColumn("NhanVienID", typeof(int)),
                new DataColumn("HoVaTenNhanVien", typeof(string)),
                new DataColumn("KhachHangID", typeof(int)),
                new DataColumn("HoVaTenKhachHang", typeof(string)),
                new DataColumn("NgayLap", typeof(DateTime)),
                new DataColumn("GhiChuHoaDon", typeof(string)),
                new DataColumn("TongTienHoaDon", typeof(int))
            });

                    // Tái sử dụng LINQ từ hàm Load để lấy dữ liệu xuất
                    var dsHoaDon = context.HoaDon
                        .Include(r => r.NhanVien)
                        .Include(r => r.KhachHang)
                        .Include(r => r.HoaDon_ChiTiet)
                        .AsEnumerable()
                        .Select(r => new {
                            ID = Convert.ToInt32(r.ID),
                            NhanVienID = Convert.ToInt32(r.NhanVienID),
                            HoVaTenNhanVien = r.NhanVien?.HoVaTen,
                            KhachHangID = Convert.ToInt32(r.KhachHangID),
                            HoVaTenKhachHang = r.KhachHang?.HoVaTen,
                            NgayLap = r.NgayLap,
                            GhiChuHoaDon = r.GhiChuHoaDon,
                            TongTienHoaDon = r.HoaDon_ChiTiet.Sum(ct => Convert.ToInt32(ct.SoLuongBan) * Convert.ToInt32(ct.DonGiaBan))
                        }).ToList();

                    if (dsHoaDon != null)
                    {
                        foreach (var p in dsHoaDon)
                        {
                            table.Rows.Add(p.ID, p.NhanVienID, p.HoVaTenNhanVien, p.KhachHangID, p.HoVaTenKhachHang, p.NgayLap, p.GhiChuHoaDon, p.TongTienHoaDon);
                        }
                    }

                    using (XLWorkbook wb = new XLWorkbook())
                    {
                        var sheet = wb.Worksheets.Add(table, "HoaDon");
                        sheet.Columns().AdjustToContents(); // Tự động căn chỉnh độ rộng cột
                        wb.SaveAs(saveFileDialog.FileName);
                        MessageBox.Show("Đã xuất dữ liệu ra tập tin Excel thành công.", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }
}
