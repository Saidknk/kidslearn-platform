using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace KidsLearnMVC.Models
{
    public class UserGameProgress
    {
        [Key]
        public long Id { get; set; }

        [Required]
        public int UserId { get; set; }

        [Required]
        public int GameId { get; set; }

        public int Plays { get; set; } = 0;

        public int Correct { get; set; } = 0;

        public int Wrong { get; set; } = 0;

        public int BestStreak { get; set; } = 0;

        public byte ProgressPercent { get; set; } = 0;

        public int TotalSeconds { get; set; } = 0;

        public DateTime? LastPlayed { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Navigation properties
        [ForeignKey("UserId")]
        public virtual User User { get; set; }

        [ForeignKey("GameId")]
        public virtual Game Game { get; set; }
    }
}

