namespace QLBH_THOTNOT.Models
{
    public class AddToCartRequest
    {
        public int SanPhamId { get; set; }
        public int Quantity { get; set; }
    }

    public class UpdateQuantityRequest
    {
        public int GioHangItemId { get; set; }
        public int Quantity { get; set; }
    }

    public class RemoveFromCartRequest
    {
        public int GioHangItemId { get; set; }
    }
}