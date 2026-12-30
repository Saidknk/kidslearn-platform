using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace KidsLearnMVC.Models
{
    public class Quiz
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int GameId { get; set; }

        [Required]
        [StringLength(500)]
        public string Question { get; set; }

        [Required]
        [StringLength(255)]
        public string OptionA { get; set; }

        [Required]
        [StringLength(255)]
        public string OptionB { get; set; }

        [Required]
        [StringLength(255)]
        public string OptionC { get; set; }

        [Required]
        [StringLength(255)]
        public string OptionD { get; set; }

        [Required]
        [StringLength(1)]
        public string CorrectAnswer { get; set; } // A, B, C, or D

        [StringLength(1000)]
        public string Explanation { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Navigation properties
        [ForeignKey("GameId")]
        public virtual Game Game { get; set; }

        public virtual ICollection<QuizAttempt> Attempts { get; set; }
    }
}

