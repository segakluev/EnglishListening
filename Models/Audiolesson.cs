
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;

namespace MvcEnglishListening.Models
{
    public class AudioLesson
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Название урока")]
        public string? Title { get; set; }

        [Required]
        [Display(Name = "Описание")]
        public string? Description { get; set; }

        [Display(Name = "Категория (нефтегазовая тематика)")]
        public string? Category { get; set; }

        [Required]
        [Display(Name = "Уровень сложности")]
        public DifficultyLevel Level { get; set; }

        [Required]
        [Display(Name = "Файл аудио")]
        public string? AudioFilePath { get; set; }

        [Display(Name = "Транскрипт")]
        public string? Transcript { get; set; }

        [Display(Name = "Словарь терминов (JSON)")]
        public string? VocabularyJson { get; set; }

        [Display(Name = "Дата создания")]
        public DateTime CreatedDate { get; set; } = DateTime.Now;

        [Display(Name = "Длительность (секунды)")]
        public int DurationSeconds { get; set; }

        // Навигационное свойство для вопросов
        public virtual ICollection<Question> Questions { get; set; } = new List<Question>();

        // Навигационное свойство для результатов студентов
        public virtual ICollection<StudentResult> StudentResults { get; set; } = new List<StudentResult>();

        // БИЗНЕС-ЛОГИКА

        /// <summary>
        /// Получить список терминов из JSON
        /// </summary>
        public Dictionary<string, string> GetVocabulary()
        {
            if (string.IsNullOrEmpty(VocabularyJson))
                return new Dictionary<string, string>();

            try
            {
                return System.Text.Json.JsonSerializer
                    .Deserialize<Dictionary<string, string>>(VocabularyJson)
                    ?? new Dictionary<string, string>();
            }
            catch
            {
                return new Dictionary<string, string>();
            }
        }

        /// <summary>
        /// Установить словарь терминов в JSON
        /// </summary>
        public void SetVocabulary(Dictionary<string, string> vocabulary)
        {
            VocabularyJson = System.Text.Json.JsonSerializer.Serialize(vocabulary);
        }

        /// <summary>
        /// Добавить новый термин в словарь
        /// </summary>
        public void AddVocabularyTerm(string term, string definition)
        {
            var vocab = GetVocabulary();
            vocab[term] = definition;
            SetVocabulary(vocab);
        }

        /// <summary>
        /// Рассчитать процент понимания на основе правильных ответов
        /// </summary>
        public double CalculateComprehensionPercentage(int correctAnswers, int totalQuestions)
        {
            if (totalQuestions == 0) return 0;
            return Math.Round((double)correctAnswers / totalQuestions * 100, 2);
        }

        /// <summary>
        /// Получить рекомендации по изучению на основе уровня
        /// </summary>
        public string GetStudyRecommendation()
        {
            return Level switch
            {
                DifficultyLevel.Beginner => "Рекомендуется прослушать аудио 3-4 раза, обращая внимание на ключевые слова.",
                DifficultyLevel.Intermediate => "Попробуйте понять общий смысл, затем проработайте детали.",
                DifficultyLevel.Advanced => "Сфокусируйтесь на деталях и профессиональной терминологии.",
                DifficultyLevel.Expert => "Анализируйте стиль речи и профессиональный контекст.",
                _ => "Начните с прослушивания без транскрипта."
            };
        }

        /// <summary>
        /// Форматированное время аудио
        /// </summary>
        public string GetFormattedDuration()
        {
            var timeSpan = TimeSpan.FromSeconds(DurationSeconds);
            return $"{(int)timeSpan.TotalMinutes}:{timeSpan.Seconds:00}";
        }
    }

    public enum DifficultyLevel
    {
        [Display(Name = "Начальный")]
        Beginner,

        [Display(Name = "Средний")]
        Intermediate,

        [Display(Name = "Продвинутый")]
        Advanced,

        [Display(Name = "Эксперт")]
        Expert
    }
}