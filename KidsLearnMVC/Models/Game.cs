using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace KidsLearnMVC.Models
{
    public class Game
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(120)]
        public string Name { get; set; }

        [Required]
        [StringLength(20)]
        public string Type { get; set; } // math, word, memory

        [Required]
        public int CategoryId { get; set; }

        public int Points { get; set; } = 0;

        [StringLength(500)]
        public string Description { get; set; }

        [StringLength(1000)]
        public string Instructions { get; set; }

        [StringLength(20)]
        public string Difficulty { get; set; } = "Beginner"; // Beginner, Intermediate, Advanced

        public int MinAge { get; set; } = 5;

        public int MaxAge { get; set; } = 12;

        public int EstimatedMinutes { get; set; } = 5;

        public bool IsPublished { get; set; } = true;

        public int? CreatedByUserId { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Navigation properties
        [ForeignKey("CategoryId")]
        public virtual Category Category { get; set; }

        [ForeignKey("CreatedByUserId")]
        public virtual User CreatedBy { get; set; }

        public virtual ICollection<UserGameProgress> UserProgress { get; set; }
        public virtual ICollection<Favorite> Favorites { get; set; }
        public virtual ICollection<Rating> Ratings { get; set; }
        public virtual ICollection<Quiz> Quizzes { get; set; }

        [NotMapped]
        public double AverageRating { get; set; }

        [NotMapped]
        public int TotalRatings { get; set; }
    }
}

