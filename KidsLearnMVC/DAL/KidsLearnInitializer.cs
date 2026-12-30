using System;
using System.Collections.Generic;
using System.Data.Entity;
using KidsLearnMVC.Models;
using KidsLearnMVC.Helpers;

namespace KidsLearnMVC.DAL
{
    public class KidsLearnInitializer : CreateDatabaseIfNotExists<KidsLearnContext>
    {
        protected override void Seed(KidsLearnContext context)
        {
            // Create default categories
            var categories = new List<Category>
            {
                new Category 
                { 
                    Name = "Math Games", 
                    Description = "Fun mathematical challenges and puzzles",
                    IconClass = "fas fa-calculator",
                    IsActive = true,
                    CreatedAt = DateTime.Now
                },
                new Category 
                { 
                    Name = "Word Games", 
                    Description = "Spelling and vocabulary building games",
                    IconClass = "fas fa-font",
                    IsActive = true,
                    CreatedAt = DateTime.Now
                },
                new Category 
                { 
                    Name = "Memory Games", 
                    Description = "Pattern matching and memory improvement",
                    IconClass = "fas fa-brain",
                    IsActive = true,
                    CreatedAt = DateTime.Now
                },
                new Category 
                { 
                    Name = "Logic Games", 
                    Description = "Critical thinking and problem solving",
                    IconClass = "fas fa-puzzle-piece",
                    IsActive = true,
                    CreatedAt = DateTime.Now
                }
            };

            categories.ForEach(c => context.Categories.Add(c));
            context.SaveChanges();

            // Without an admin account the default games have no creator
            int? adminUserId = CreateAdminFromEnvironment(context);

            // Create default games
            var games = new List<Game>
            {
                new Game
                {
                    Name = "Math Adventure",
                    Type = "math",
                    CategoryId = 1,
                    Points = 15,
                    Description = "Solve math problems and earn points!",
                    Instructions = "Answer arithmetic questions correctly to advance through levels.",
                    Difficulty = "Beginner",
                    MinAge = 5,
                    MaxAge = 8,
                    EstimatedMinutes = 10,
                    IsPublished = true,
                    CreatedByUserId = adminUserId,
                    CreatedAt = DateTime.Now
                },
                new Game
                {
                    Name = "Word Challenge",
                    Type = "word",
                    CategoryId = 2,
                    Points = 10,
                    Description = "Spell words correctly!",
                    Instructions = "Choose the correct spelling from multiple options.",
                    Difficulty = "Beginner",
                    MinAge = 6,
                    MaxAge = 10,
                    EstimatedMinutes = 8,
                    IsPublished = true,
                    CreatedByUserId = adminUserId,
                    CreatedAt = DateTime.Now
                },
                new Game
                {
                    Name = "Memory Match",
                    Type = "memory",
                    CategoryId = 3,
                    Points = 5,
                    Description = "Find matching pairs!",
                    Instructions = "Click on cards to flip them and find matching pairs.",
                    Difficulty = "Medium",
                    MinAge = 5,
                    MaxAge = 12,
                    EstimatedMinutes = 5,
                    IsPublished = true,
                    CreatedByUserId = adminUserId,
                    CreatedAt = DateTime.Now
                },
                new Game
                {
                    Name = "Advanced Math Pro",
                    Type = "math",
                    CategoryId = 1,
                    Points = 25,
                    Description = "Advanced arithmetic and problem solving",
                    Instructions = "Solve complex math problems including multiplication and division.",
                    Difficulty = "Advanced",
                    MinAge = 9,
                    MaxAge = 12,
                    EstimatedMinutes = 15,
                    IsPublished = true,
                    CreatedByUserId = adminUserId,
                    CreatedAt = DateTime.Now
                },
                new Game
                {
                    Name = "Math Explorer",
                    Type = "math",
                    CategoryId = 1,
                    Points = 20,
                    Description = "Medium-level math challenges with multiplication and division!",
                    Instructions = "Solve multiplication, division, and multi-digit addition and subtraction problems.",
                    Difficulty = "Medium",
                    MinAge = 7,
                    MaxAge = 10,
                    EstimatedMinutes = 12,
                    IsPublished = true,
                    CreatedByUserId = adminUserId,
                    CreatedAt = DateTime.Now
                }
            };

            games.ForEach(g => context.Games.Add(g));
            context.SaveChanges();

            // Create sample quizzes for Math Adventure
            var quizzes = new List<Quiz>
            {
                new Quiz
                {
                    GameId = 1,
                    Question = "What is 5 + 3?",
                    OptionA = "6",
                    OptionB = "7",
                    OptionC = "8",
                    OptionD = "9",
                    CorrectAnswer = "C",
                    Explanation = "5 + 3 = 8",
                    IsActive = true
                },
                new Quiz
                {
                    GameId = 1,
                    Question = "What is 10 - 4?",
                    OptionA = "5",
                    OptionB = "6",
                    OptionC = "7",
                    OptionD = "8",
                    CorrectAnswer = "B",
                    Explanation = "10 - 4 = 6",
                    IsActive = true
                },
                new Quiz
                {
                    GameId = 2,
                    Question = "How do you spell the word for a small furry pet that purrs?",
                    OptionA = "Kat",
                    OptionB = "Cat",
                    OptionC = "Catt",
                    OptionD = "Cot",
                    CorrectAnswer = "B",
                    Explanation = "The correct spelling is 'Cat'",
                    IsActive = true
                },
                // Math Explorer (Medium) Questions - GameId 5
                new Quiz
                {
                    GameId = 5,
                    Question = "What is 7 × 3?",
                    OptionA = "18",
                    OptionB = "21",
                    OptionC = "24",
                    OptionD = "28",
                    CorrectAnswer = "B",
                    Explanation = "7 × 3 = 21",
                    IsActive = true
                },
                new Quiz
                {
                    GameId = 5,
                    Question = "What is 45 + 28?",
                    OptionA = "63",
                    OptionB = "73",
                    OptionC = "83",
                    OptionD = "93",
                    CorrectAnswer = "B",
                    Explanation = "45 + 28 = 73",
                    IsActive = true
                },
                new Quiz
                {
                    GameId = 5,
                    Question = "What is 56 - 29?",
                    OptionA = "27",
                    OptionB = "37",
                    OptionC = "25",
                    OptionD = "35",
                    CorrectAnswer = "A",
                    Explanation = "56 - 29 = 27",
                    IsActive = true
                },
                new Quiz
                {
                    GameId = 5,
                    Question = "What is 24 ÷ 6?",
                    OptionA = "3",
                    OptionB = "4",
                    OptionC = "5",
                    OptionD = "6",
                    CorrectAnswer = "B",
                    Explanation = "24 ÷ 6 = 4",
                    IsActive = true
                },
                new Quiz
                {
                    GameId = 5,
                    Question = "What is 9 × 5?",
                    OptionA = "40",
                    OptionB = "45",
                    OptionC = "50",
                    OptionD = "54",
                    CorrectAnswer = "B",
                    Explanation = "9 × 5 = 45",
                    IsActive = true
                },
                new Quiz
                {
                    GameId = 5,
                    Question = "What is 63 ÷ 9?",
                    OptionA = "6",
                    OptionB = "7",
                    OptionC = "8",
                    OptionD = "9",
                    CorrectAnswer = "B",
                    Explanation = "63 ÷ 9 = 7",
                    IsActive = true
                },
                new Quiz
                {
                    GameId = 5,
                    Question = "What is 8 × 7?",
                    OptionA = "48",
                    OptionB = "54",
                    OptionC = "56",
                    OptionD = "64",
                    CorrectAnswer = "C",
                    Explanation = "8 × 7 = 56",
                    IsActive = true
                },
                new Quiz
                {
                    GameId = 5,
                    Question = "What is 82 + 39?",
                    OptionA = "111",
                    OptionB = "121",
                    OptionC = "131",
                    OptionD = "141",
                    CorrectAnswer = "B",
                    Explanation = "82 + 39 = 121",
                    IsActive = true
                },
                new Quiz
                {
                    GameId = 5,
                    Question = "What is 100 - 47?",
                    OptionA = "43",
                    OptionB = "53",
                    OptionC = "63",
                    OptionD = "73",
                    CorrectAnswer = "B",
                    Explanation = "100 - 47 = 53",
                    IsActive = true
                },
                new Quiz
                {
                    GameId = 5,
                    Question = "What is 6 × 8?",
                    OptionA = "42",
                    OptionB = "48",
                    OptionC = "54",
                    OptionD = "56",
                    CorrectAnswer = "B",
                    Explanation = "6 × 8 = 48",
                    IsActive = true
                },
                new Quiz
                {
                    GameId = 5,
                    Question = "What is 72 ÷ 8?",
                    OptionA = "7",
                    OptionB = "8",
                    OptionC = "9",
                    OptionD = "10",
                    CorrectAnswer = "C",
                    Explanation = "72 ÷ 8 = 9",
                    IsActive = true
                },
                new Quiz
                {
                    GameId = 5,
                    Question = "What is 125 + 88?",
                    OptionA = "203",
                    OptionB = "213",
                    OptionC = "223",
                    OptionD = "233",
                    CorrectAnswer = "B",
                    Explanation = "125 + 88 = 213",
                    IsActive = true
                },
                new Quiz
                {
                    GameId = 5,
                    Question = "What is 4 × 9?",
                    OptionA = "32",
                    OptionB = "36",
                    OptionC = "40",
                    OptionD = "45",
                    CorrectAnswer = "B",
                    Explanation = "4 × 9 = 36",
                    IsActive = true
                },
                new Quiz
                {
                    GameId = 5,
                    Question = "What is 54 ÷ 6?",
                    OptionA = "7",
                    OptionB = "8",
                    OptionC = "9",
                    OptionD = "10",
                    CorrectAnswer = "C",
                    Explanation = "54 ÷ 6 = 9",
                    IsActive = true
                },
                new Quiz
                {
                    GameId = 5,
                    Question = "What is 67 + 45?",
                    OptionA = "102",
                    OptionB = "112",
                    OptionC = "122",
                    OptionD = "132",
                    CorrectAnswer = "B",
                    Explanation = "67 + 45 = 112",
                    IsActive = true
                }
            };

            quizzes.ForEach(q => context.Quizzes.Add(q));
            context.SaveChanges();

            base.Seed(context);
        }

        /// <summary>
        /// Create the first admin account from KIDSLEARN_ADMIN_EMAIL and KIDSLEARN_ADMIN_PASSWORD.
        /// Returns its Id, or null when one of the two variables is not set.
        /// </summary>
        private static int? CreateAdminFromEnvironment(KidsLearnContext context)
        {
            string email = Environment.GetEnvironmentVariable("KIDSLEARN_ADMIN_EMAIL");
            string password = Environment.GetEnvironmentVariable("KIDSLEARN_ADMIN_PASSWORD");

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
                return null;

            var adminUser = new User
            {
                FirstName = "Admin",
                LastName = "User",
                Email = email.Trim().ToLower(),
                Password = PasswordHelper.HashPassword(password),
                UserType = "admin",
                IsActive = true,
                CreatedAt = DateTime.Now
            };
            context.Users.Add(adminUser);
            context.SaveChanges();

            return adminUser.Id;
        }
    }
}

