using System.Data.Entity;
using KidsLearnMVC.Models;

namespace KidsLearnMVC.DAL
{
    public class KidsLearnContext : DbContext
    {
        public KidsLearnContext() : base("KidsLearnContext")
        {
            // Enable lazy loading
            Configuration.LazyLoadingEnabled = true;
            Configuration.ProxyCreationEnabled = true;
        }

        public DbSet<User> Users { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Game> Games { get; set; }
        public DbSet<Quiz> Quizzes { get; set; }
        public DbSet<UserGameProgress> UserGameProgress { get; set; }
        public DbSet<Favorite> Favorites { get; set; }
        public DbSet<Rating> Ratings { get; set; }
        public DbSet<Session> Sessions { get; set; }
        public DbSet<QuizAttempt> QuizAttempts { get; set; }

        protected override void OnModelCreating(DbModelBuilder modelBuilder)
        {
            // Configure User table
            modelBuilder.Entity<User>()
                .Property(u => u.UserType)
                .IsRequired();

            modelBuilder.Entity<User>()
                .Property(u => u.Email)
                .HasMaxLength(190);

            modelBuilder.Entity<User>()
                .Property(u => u.UsernameChild)
                .HasMaxLength(100);

            // Configure Game table
            modelBuilder.Entity<Game>()
                .Property(g => g.Type)
                .IsRequired();

            modelBuilder.Entity<Game>()
                .HasRequired(g => g.Category)
                .WithMany(c => c.Games)
                .HasForeignKey(g => g.CategoryId)
                .WillCascadeOnDelete(false);

            // Configure UserGameProgress with composite unique constraint
            modelBuilder.Entity<UserGameProgress>()
                .HasRequired(ugp => ugp.User)
                .WithMany(u => u.GameProgress)
                .HasForeignKey(ugp => ugp.UserId)
                .WillCascadeOnDelete(true);

            modelBuilder.Entity<UserGameProgress>()
                .HasRequired(ugp => ugp.Game)
                .WithMany(g => g.UserProgress)
                .HasForeignKey(ugp => ugp.GameId)
                .WillCascadeOnDelete(true);

            // Configure Favorite relationships
            modelBuilder.Entity<Favorite>()
                .HasRequired(f => f.User)
                .WithMany(u => u.Favorites)
                .HasForeignKey(f => f.UserId)
                .WillCascadeOnDelete(true);

            modelBuilder.Entity<Favorite>()
                .HasRequired(f => f.Game)
                .WithMany(g => g.Favorites)
                .HasForeignKey(f => f.GameId)
                .WillCascadeOnDelete(true);

            // Configure Rating relationships
            modelBuilder.Entity<Rating>()
                .HasRequired(r => r.User)
                .WithMany(u => u.Ratings)
                .HasForeignKey(r => r.UserId)
                .WillCascadeOnDelete(true);

            modelBuilder.Entity<Rating>()
                .HasRequired(r => r.Game)
                .WithMany(g => g.Ratings)
                .HasForeignKey(r => r.GameId)
                .WillCascadeOnDelete(true);

            // Configure Session relationships
            modelBuilder.Entity<Session>()
                .HasRequired(s => s.User)
                .WithMany()
                .HasForeignKey(s => s.UserId)
                .WillCascadeOnDelete(true);

            // Configure Quiz relationships
            modelBuilder.Entity<Quiz>()
                .HasRequired(q => q.Game)
                .WithMany(g => g.Quizzes)
                .HasForeignKey(q => q.GameId)
                .WillCascadeOnDelete(true);

            // Configure QuizAttempt relationships
            modelBuilder.Entity<QuizAttempt>()
                .HasRequired(qa => qa.User)
                .WithMany(u => u.QuizAttempts)
                .HasForeignKey(qa => qa.UserId)
                .WillCascadeOnDelete(true);

            modelBuilder.Entity<QuizAttempt>()
                .HasRequired(qa => qa.Quiz)
                .WithMany(q => q.Attempts)
                .HasForeignKey(qa => qa.QuizId)
                .WillCascadeOnDelete(true);

            base.OnModelCreating(modelBuilder);
        }
    }
}

