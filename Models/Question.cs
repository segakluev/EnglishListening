// Models/Question.cs
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;

namespace MvcEnglishListening.Models
{
    public class Question
    {
        public int Id { get; set; }

        [Required]
        public int AudioLessonId { get; set; }

        [Required]
        [Display(Name = "Текст вопроса")]
        public string? QuestionText { get; set; }

        [Required]
        [Display(Name = "Тип вопроса")]
        public QuestionType Type { get; set; }

        [Display(Name = "Варианты ответов (JSON)")]
        public string? OptionsJson { get; set; }

        [Required]
        [Display(Name = "Правильный ответ")]
        public string? CorrectAnswer { get; set; }

        [Display(Name = "Объяснение ответа")]
        public string? Explanation { get; set; }

        [Display(Name = "Баллы за вопрос")]
        public int Points { get; set; } = 1;

        [Display(Name = "Время в аудио (секунды)")]
        public int AudioTimestamp { get; set; }

        // Навигационное свойство
        public virtual AudioLesson AudioLesson { get; set; }

        // БИЗНЕС-ЛОГИКА

        /// <summary>
        /// Получить список вариантов ответов
        /// </summary>
        public List<string> GetOptions()
        {
            if (string.IsNullOrEmpty(OptionsJson) || Type == QuestionType.OpenEnded)
                return new List<string>();

            try
            {
                return System.Text.Json.JsonSerializer
                    .Deserialize<List<string>>(OptionsJson)
                    ?? new List<string>();
            }
            catch
            {
                return new List<string>();
            }
        }

        /// <summary>
        /// Установить варианты ответов
        /// </summary>
        public void SetOptions(List<string> options)
        {
            OptionsJson = System.Text.Json.JsonSerializer.Serialize(options);
        }

        /// <summary>
        /// Проверить ответ пользователя
        /// </summary>
        public QuestionResult CheckAnswer(string userAnswer)
        {
            bool isCorrect;
            double scoreEarned = 0;

            switch (Type)
            {
                case QuestionType.MultipleChoice:
                case QuestionType.TrueFalse:
                    isCorrect = string.Equals(userAnswer?.Trim(), CorrectAnswer?.Trim(),
                        StringComparison.OrdinalIgnoreCase);
                    break;

                case QuestionType.FillBlank:
                    // Для заполнения пробелов допускаем небольшие вариации
                    var correctWords = CorrectAnswer.ToLower().Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    var userWords = userAnswer?.ToLower().Split(' ', StringSplitOptions.RemoveEmptyEntries) ?? Array.Empty<string>();
                    isCorrect = correctWords.Intersect(userWords).Any();
                    break;

                case QuestionType.OpenEnded:
                    // Для открытых вопросов проверяем ключевые слова
                    var keywords = CorrectAnswer.ToLower().Split(',')
                        .Select(k => k.Trim())
                        .Where(k => !string.IsNullOrEmpty(k))
                        .ToList();

                    var userAnswerLower = userAnswer?.ToLower() ?? "";
                    isCorrect = keywords.Any(keyword =>
                        userAnswerLower.Contains(keyword) ||
                        LevenshteinDistance(userAnswerLower, keyword) <= 2);
                    break;

                default:
                    isCorrect = false;
                    break;
            }

            if (isCorrect)
            {
                scoreEarned = Points;
            }

            return new QuestionResult
            {
                IsCorrect = isCorrect,
                ScoreEarned = scoreEarned,
                Explanation = Explanation,
                CorrectAnswer = CorrectAnswer
            };
        }

        /// <summary>
        /// Расстояние Левенштейна для сравнения строк
        /// </summary>
        private static int LevenshteinDistance(string s, string t)
        {
            if (string.IsNullOrEmpty(s))
                return string.IsNullOrEmpty(t) ? 0 : t.Length;

            if (string.IsNullOrEmpty(t))
                return s.Length;

            int n = s.Length;
            int m = t.Length;
            var d = new int[n + 1, m + 1];

            for (int i = 0; i <= n; d[i, 0] = i++) { }
            for (int j = 0; j <= m; d[0, j] = j++) { }

            for (int i = 1; i <= n; i++)
            {
                for (int j = 1; j <= m; j++)
                {
                    int cost = (t[j - 1] == s[i - 1]) ? 0 : 1;
                    d[i, j] = Math.Min(
                        Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1),
                        d[i - 1, j - 1] + cost);
                }
            }

            return d[n, m];
        }

        /// <summary>
        /// Получить форматированное время
        /// </summary>
        public string GetFormattedTimestamp()
        {
            var timeSpan = TimeSpan.FromSeconds(AudioTimestamp);
            return $"{(int)timeSpan.TotalMinutes}:{timeSpan.Seconds:00}";
        }
    }

    public enum QuestionType
    {
        [Display(Name = "Множественный выбор")]
        MultipleChoice,

        [Display(Name = "Верно/Неверно")]
        TrueFalse,

        [Display(Name = "Заполнить пропуск")]
        FillBlank,

        [Display(Name = "Открытый вопрос")]
        OpenEnded
    }

    public class QuestionResult
    {
        public bool IsCorrect { get; set; }
        public double ScoreEarned { get; set; }
        public string Explanation { get; set; }
        public string CorrectAnswer { get; set; }
    }
}