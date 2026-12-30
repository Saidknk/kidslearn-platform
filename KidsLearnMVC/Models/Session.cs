using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace KidsLearnMVC.Models
{
    public class Session
    {
        [Key]
        public long Id { get; set; }

        [Required]
        public int UserId { get; set; }

        public DateTime LoginTime { get; set; } = DateTime.Now;

        // Navigation properties
        [ForeignKey("UserId")]
        public virtual User User { get; set; }
    }
}

