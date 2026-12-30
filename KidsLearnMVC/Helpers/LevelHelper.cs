using System;

namespace KidsLearnMVC.Helpers
{
    public static class LevelHelper
    {
        // Points needed for each level (100 points per level)
        private const int POINTS_PER_LEVEL = 100;
        
        // Maximum level
        public const int MAX_LEVEL = 6;

        // Level names and emojis
        private static readonly string[] LevelEmojis = { 
            "🏅",  // Level 1: Bronze Medal (0-99 points)
            "🥉",  // Level 2: Bronze Trophy (100-199 points)
            "🥈",  // Level 3: Silver Trophy (200-299 points)
            "🥇",  // Level 4: Gold Trophy (300-399 points)
            "🎖️",  // Level 5: Military Medal (400-499 points)
            "🏆"   // Level 6: Championship Trophy (500+ points)
        };

        private static readonly string[] LevelNames = {
            "Beginner",
            "Bronze Star",
            "Silver Star", 
            "Gold Star",
            "Diamond Star",
            "Champion"
        };

        private static readonly string[] LevelColors = {
            "#CD7F32", // Bronze
            "#CD7F32", // Bronze
            "#C0C0C0", // Silver
            "#FFD700", // Gold
            "#B9F2FF", // Diamond
            "#FF6B6B"  // Champion Red
        };

        /// <summary>
        /// Calculate level based on total points
        /// </summary>
        public static int GetLevel(int totalPoints)
        {
            int level = (totalPoints / POINTS_PER_LEVEL) + 1;
            return Math.Min(level, MAX_LEVEL);
        }

        /// <summary>
        /// Get emoji for a specific level
        /// </summary>
        public static string GetLevelEmoji(int level)
        {
            if (level < 1) level = 1;
            if (level > MAX_LEVEL) level = MAX_LEVEL;
            return LevelEmojis[level - 1];
        }

        /// <summary>
        /// Get level name
        /// </summary>
        public static string GetLevelName(int level)
        {
            if (level < 1) level = 1;
            if (level > MAX_LEVEL) level = MAX_LEVEL;
            return LevelNames[level - 1];
        }

        /// <summary>
        /// Get level color
        /// </summary>
        public static string GetLevelColor(int level)
        {
            if (level < 1) level = 1;
            if (level > MAX_LEVEL) level = MAX_LEVEL;
            return LevelColors[level - 1];
        }

        /// <summary>
        /// Get points needed for next level
        /// </summary>
        public static int GetPointsForNextLevel(int currentLevel)
        {
            if (currentLevel >= MAX_LEVEL) return 0;
            return currentLevel * POINTS_PER_LEVEL;
        }

        /// <summary>
        /// Get current level progress (0-100%)
        /// </summary>
        public static int GetLevelProgress(int totalPoints)
        {
            int currentLevel = GetLevel(totalPoints);
            if (currentLevel >= MAX_LEVEL) return 100;
            
            int pointsInCurrentLevel = totalPoints % POINTS_PER_LEVEL;
            return (pointsInCurrentLevel * 100) / POINTS_PER_LEVEL;
        }

        /// <summary>
        /// Get points remaining to reach next level
        /// </summary>
        public static int GetPointsToNextLevel(int totalPoints)
        {
            int currentLevel = GetLevel(totalPoints);
            if (currentLevel >= MAX_LEVEL) return 0;
            
            int pointsInCurrentLevel = totalPoints % POINTS_PER_LEVEL;
            return POINTS_PER_LEVEL - pointsInCurrentLevel;
        }

        /// <summary>
        /// Check if user just leveled up
        /// </summary>
        public static bool CheckLevelUp(int oldPoints, int newPoints)
        {
            return GetLevel(oldPoints) < GetLevel(newPoints);
        }

        /// <summary>
        /// Get reward message for reaching a level
        /// </summary>
        public static string GetLevelReward(int level)
        {
            switch (level)
            {
                case 1:
                    return "Welcome to KidsLearn! Keep playing to unlock new features!";
                case 2:
                    return "🎉 Bronze Star unlocked! You've earned special badges!";
                case 3:
                    return "🎉 Silver Star achieved! New game modes unlocked!";
                case 4:
                    return "🎉 Gold Star earned! You're becoming a master!";
                case 5:
                    return "🎉 Diamond Star! Almost at the top! Keep going!";
                case 6:
                    return "🏆 CHAMPION! You've reached the highest level! Amazing work!";
                default:
                    return "Great job!";
            }
        }
    }
}

