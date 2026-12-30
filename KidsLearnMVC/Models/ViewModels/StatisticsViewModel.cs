using System;
using System.Collections.Generic;

namespace KidsLearnMVC.Models.ViewModels
{
    public class StatisticsViewModel
    {
        public int TotalUsers { get; set; }
        public int Children { get; set; }
        public int Parents { get; set; }
        public int Admins { get; set; }
        
        public int TotalGames { get; set; }
        public int PublishedGames { get; set; }
        public int TotalCategories { get; set; }
        
        public int TotalPlays { get; set; }
        public int TotalQuizAttempts { get; set; }
        public int CorrectAnswers { get; set; }
        
        public int TotalSessions { get; set; }
        public int TodaySessions { get; set; }
        
        public int TotalFavorites { get; set; }
        public int TotalRatings { get; set; }
        public double AverageRating { get; set; }
    }

    public class DailyStatViewModel
    {
        public DateTime? Date { get; set; }
        public int Count { get; set; }
    }
}

