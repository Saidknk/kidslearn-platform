using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using KidsLearnMVC.Helpers;

namespace KidsLearnMVC.Models
{
    public class User
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string FirstName { get; set; }

        [Required]
        [StringLength(100)]
        public string LastName { get; set; }

        [StringLength(190)]
        public string Email { get; set; } // For parents and admins

        [StringLength(100)]
        [Index(IsUnique = false)]
        public string UsernameChild { get; set; } // For children

        [StringLength(255)]
        public string Password { get; set; } // For parents and admins

        [StringLength(255)]
        public string Pin { get; set; } // For children

        [Required]
        [StringLength(20)]
        public string UserType { get; set; } // child, parent, admin

        public byte? Age { get; set; }

        [StringLength(190)]
        public string ParentEmail { get; set; }

        public int TotalPoints { get; set; } = 0;

        public int GamesPlayed { get; set; } = 0;

        public int Level { get; set; } = 1;

        public int Streak { get; set; } = 0;

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public DateTime? LastLoginDate { get; set; }

        // Navigation properties
        public virtual ICollection<UserGameProgress> GameProgress { get; set; }
        public virtual ICollection<Favorite> Favorites { get; set; }
        public virtual ICollection<Rating> Ratings { get; set; }
        public virtual ICollection<QuizAttempt> QuizAttempts { get; set; }
        public virtual ICollection<Game> CreatedGames { get; set; }

        [NotMapped]
        public string FullName => $"{FirstName} {LastName}";
        
        // Level System Properties
        [NotMapped]
        public int CurrentLevel 
        { 
            get { return LevelHelper.GetLevel(TotalPoints); }
        }
        
        [NotMapped]
        public string LevelEmoji
        {
            get { return LevelHelper.GetLevelEmoji(CurrentLevel); }
        }
        
        [NotMapped]
        public string LevelName
        {
            get { return LevelHelper.GetLevelName(CurrentLevel); }
        }
        
        [NotMapped]
        public string LevelColor
        {
            get { return LevelHelper.GetLevelColor(CurrentLevel); }
        }
        
        [NotMapped]
        public int LevelProgress
        {
            get { return LevelHelper.GetLevelProgress(TotalPoints); }
        }
        
        [NotMapped]
        public int PointsToNextLevel
        {
            get { return LevelHelper.GetPointsToNextLevel(TotalPoints); }
        }
    }
}

