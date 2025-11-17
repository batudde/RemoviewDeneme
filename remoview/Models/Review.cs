using System.ComponentModel.DataAnnotations;

namespace remoview.Models
{
    public class Review
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(1000)] // Yorum uzunluğu sınırı
        public string Comment { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Hangi filme, hangi kullanıcı tarafından yapıldı
        public int FilmId { get; set; }
        public int UserId { get; set; }

        // İlişkiler
        public virtual Film Film { get; set; }
        public virtual User User { get; set; }
    }
}