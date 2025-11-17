using System.ComponentModel.DataAnnotations;

namespace remoview.Models
{
    public class Film
    {
        public int Id { get; set; }
        [Required]
        public string Title { get; set; } // Film İsmi
        // public string? Genre { get; set; } // <-- BU SATIRI SİLİN
        public string? PosterUrl { get; set; } // Kapak Fotoğrafı (URL)

        // İlişkiler: Bir filmin birden fazla puanı ve yorumu olabilir
        public virtual ICollection<Rating> Ratings { get; set; } = new List<Rating>();
        public virtual ICollection<Review> Reviews { get; set; } = new List<Review>();

        // YENİ EKLEME: Bir filmin birden fazla türü olabilir
        public virtual ICollection<Genre> Genres { get; set; } = new List<Genre>();
    }
}