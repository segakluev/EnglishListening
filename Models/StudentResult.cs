// Models/StudentResult.cs
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using Microsoft.AspNetCore.Identity;

namespace MvcEnglishListening.Models
{
    public class StudentResult
    {
        public int Id { get; set; }

        [Required]
        public int AudioLessonId { get; set; }

        [Required]
        [Display(Name = "ID студента")]
        public string? StudentId { get; set; }

        [Display(Name = "Имя студента")]
        public string? StudentName { get; set; }

        [Display(Name = "Группа")]
        public string? StudentGroup { get; set; }

        [Required]
        [Display(Name = "Результаты ответов (JSON)")]
        public string? AnswersJson { get; set; }

        [Display(Name = "Общий балл")]
        public double TotalScore { get; set; }

        [Display(Name = "Максимальный балл")]
        public double MaxPossibleScore { get; set; }

        [Display(Name = "Процент выполнения")]
        public double Percentage { get; set; }

        [Display(Name = "Время выполнения (секунды)")]
        public int TimeSpentSeconds { get; set; }

        [Display(Name = "Дата прохождения")]
        public DateTime CompletedDate { get; set; } = DateTime.Now;

        [Display(Name = "Сложные вопросы (JSON)")]
        public string DifficultQuestionsJson { get; set; } = "[]";

        // Связь с пользователем (если используется Identity)
        [Display(Name = "ID пользователя")]
        public int? UserId { get; set; }

        // Навигационные свойства
        public virtual AudioLesson AudioLesson { get; set; }
        public virtual User User { get; set; }

        // БИЗНЕС-ЛОГИКА

        /// <summary>
        /// Получить ответы студента
        /// </summary>
        public Dictionary<int, string> GetStudentAnswers()
        {
            if (string.IsNullOrEmpty(AnswersJson))
                return new Dictionary<int, string>();

            try
            {
                return System.Text.Json.JsonSerializer
                    .Deserialize<Dictionary<int, string>>(AnswersJson)
                    ?? new Dictionary<int, string>();
            }
            catch
            {
                return new Dictionary<int, string>();
            }
        }

        /// <summary>
        /// Установить ответы студента
        /// </summary>
        public void SetStudentAnswers(Dictionary<int, string> answers)
        {
            AnswersJson = System.Text.Json.JsonSerializer.Serialize(answers);
        }

        /// <summary>
        /// Получить список сложных вопросов
        /// </summary>
        public List<int> GetDifficultQuestions()
        {
            if (string.IsNullOrEmpty(DifficultQuestionsJson))
                return new List<int>();

            try
            {
                return System.Text.Json.JsonSerializer
                    .Deserialize<List<int>>(DifficultQuestionsJson)
                    ?? new List<int>();
            }
            catch
            {
                return new List<int>();
            }
        }

        /// <summary>
        /// Установить сложные вопросы
        /// </summary>
        public void SetDifficultQuestions(List<int> questionIds)
        {
            DifficultQuestionsJson = System.Text.Json.JsonSerializer.Serialize(questionIds);
        }

        /// <summary>
        /// Добавить сложный вопрос
        /// </summary>
        public void AddDifficultQuestion(int questionId)
        {
            var difficultQuestions = GetDifficultQuestions();
            if (!difficultQuestions.Contains(questionId))
            {
                difficultQuestions.Add(questionId);
                SetDifficultQuestions(difficultQuestions);
            }
        }

        /// <summary>
        /// Рассчитать результаты тестирования
        /// </summary>
        public void CalculateResults(AudioLesson lesson, List<Question> questions,
            Dictionary<int, string> studentAnswers)
        {
            if (lesson == null || questions == null || studentAnswers == null)
                return;

            TotalScore = 0;
            MaxPossibleScore = questions.Sum(q => q.Points);

            var difficultQuestions = new List<int>();

            foreach (var question in questions)
            {
                if (studentAnswers.TryGetValue(question.Id, out var studentAnswer))
                {
                    var result = question.CheckAnswer(studentAnswer);

                    if (result.IsCorrect)
                    {
                        TotalScore += result.ScoreEarned;
                    }
                    else
                    {
                        difficultQuestions.Add(question.Id);
                    }
                }
                else
                {
                    // Если студент не ответил на вопрос
                    difficultQuestions.Add(question.Id);
                }
            }

            Percentage = MaxPossibleScore > 0
                ? Math.Round(TotalScore / MaxPossibleScore * 100, 2)
                : 0;

            SetDifficultQuestions(difficultQuestions);
        }

        /// <summary>
        /// Получить оценку по 5-балльной шкале
        /// </summary>
        public int GetGrade()
        {
            return Percentage switch
            {
                >= 90 => 5,  // Отлично
                >= 75 => 4,  // Хорошо
                >= 60 => 3,  // Удовлетворительно
                >= 40 => 2,  // Неудовлетворительно
                _ => 1       // Плохо
            };
        }

        /// <summary>
        /// Получить рекомендации для студента
        /// </summary>
        public string GetRecommendation()
        {
            return Percentage switch
            {
                >= 90 => "Отличный результат! Можете переходить к более сложным темам.",
                >= 75 => "Хороший результат. Обратите внимание на несколько сложных моментов.",
                >= 60 => "Удовлетворительно. Рекомендуется повторить материал и пройти тест еще раз.",
                >= 40 => "Нужно больше практики. Повторите урок и профессиональную терминологию.",
                _ => "Рекомендуется начать с основ и уделить больше времени изучению."
            };
        }

        /// <summary>
        /// Форматированное время выполнения
        /// </summary>
        public string GetFormattedTimeSpent()
        {
            var timeSpan = TimeSpan.FromSeconds(TimeSpentSeconds);

            if (timeSpan.TotalHours >= 1)
                return $"{(int)timeSpan.TotalHours}:{timeSpan.Minutes:00}:{timeSpan.Seconds:00}";
            else
                return $"{timeSpan.Minutes}:{timeSpan.Seconds:00}";
        }

        /// <summary>
        /// Получить статистику по ответам
        /// </summary>
        public AnswerStatistics GetAnswerStatistics(int totalQuestions)
        {
            var answers = GetStudentAnswers();
            var answeredCount = answers.Count;

            // Подсчитываем правильные ответы
            var correctCount = 0;
            if (AudioLesson != null && AudioLesson.Questions != null)
            {
                foreach (var answer in answers)
                {
                    var question = AudioLesson.Questions.FirstOrDefault(q => q.Id == answer.Key);
                    if (question != null)
                    {
                        var result = question.CheckAnswer(answer.Value);
                        if (result.IsCorrect)
                            correctCount++;
                    }
                }
            }

            return new AnswerStatistics
            {
                TotalQuestions = totalQuestions,
                AnsweredQuestions = answeredCount,
                CorrectAnswers = correctCount,
                IncorrectAnswers = answeredCount - correctCount,
                SkippedQuestions = totalQuestions - answeredCount
            };
        }

        /// <summary>
        /// Рассчитать среднее время на вопрос
        /// </summary>
        public double GetAverageTimePerQuestion()
        {
            var answers = GetStudentAnswers();
            var answeredCount = answers.Count;

            if (answeredCount == 0) return 0;

            return Math.Round((double)TimeSpentSeconds / answeredCount, 2);
        }

        /// <summary>
        /// Проверить, прошел ли студент тест (процент >= 60)
        /// </summary>
        public bool IsPassed()
        {
            return Percentage >= 60;
        }

        /// <summary>
        /// Получить уровень успеваемости
        /// </summary>
        public string GetPerformanceLevel()
        {
            return Percentage switch
            {
                >= 90 => "Отличный",
                >= 75 => "Хороший",
                >= 60 => "Средний",
                >= 40 => "Ниже среднего",
                _ => "Низкий"
            };
        }

        /// <summary>
        /// Получить список тем для повторения на основе сложных вопросов
        /// </summary>
        public List<string> GetTopicsForReview()
        {
            var topics = new List<string>();
            var difficultQuestions = GetDifficultQuestions();

            if (AudioLesson != null && AudioLesson.Questions != null)
            {
                foreach (var questionId in difficultQuestions)
                {
                    var question = AudioLesson.Questions.FirstOrDefault(q => q.Id == questionId);
                    if (question != null)
                    {
                        var topic = GetTopicFromQuestion(question.QuestionText);
                        if (!string.IsNullOrEmpty(topic) && !topics.Contains(topic))
                            topics.Add(topic);
                    }
                }
            }

            return topics;
        }

        private string GetTopicFromQuestion(string questionText)
        {
            // Простой анализ вопроса для определения темы
            if (questionText.Contains("drill") || questionText.Contains("drilling"))
                return "Бурение";
            else if (questionText.Contains("safety") || questionText.Contains("PPE"))
                return "Безопасность";
            else if (questionText.Contains("pipeline") || questionText.Contains("maintenance"))
                return "Техобслуживание";
            else if (questionText.Contains("oil") || questionText.Contains("reservoir"))
                return "Добыча нефти";
            else
                return "Общая тематика";
        }

        /// <summary>
        /// Получить прогресс студента по времени
        /// </summary>
        public string GetTimeProgress()
        {
            if (AudioLesson == null) return "Н/Д";

            var lessonDuration = AudioLesson.DurationSeconds;
            var timeRatio = (double)TimeSpentSeconds / lessonDuration;

            return timeRatio switch
            {
                < 0.5 => "Быстро",
                < 1.0 => "Нормально",
                < 1.5 => "Медленно",
                _ => "Очень медленно"
            };
        }
    }

    /// <summary>
    /// Статистика ответов студента
    /// </summary>
    public class AnswerStatistics
    {
        public int TotalQuestions { get; set; }
        public int AnsweredQuestions { get; set; }
        public int CorrectAnswers { get; set; }
        public int IncorrectAnswers { get; set; }
        public int SkippedQuestions { get; set; }

        public double CorrectPercentage => TotalQuestions > 0
            ? Math.Round((double)CorrectAnswers / TotalQuestions * 100, 2)
            : 0;

        public double AnsweredPercentage => TotalQuestions > 0
            ? Math.Round((double)AnsweredQuestions / TotalQuestions * 100, 2)
            : 0;

        public double AccuracyPercentage => AnsweredQuestions > 0
            ? Math.Round((double)CorrectAnswers / AnsweredQuestions * 100, 2)
            : 0;
    }

    /// <summary>
    /// Модель для создания/обновления результатов
    /// </summary>
    public class StudentResultRequest
    {
        [Required]
        public int AudioLessonId { get; set; }

        [Required]
        public string StudentId { get; set; }

        public string StudentName { get; set; }
        public string StudentGroup { get; set; }

        [Required]
        public Dictionary<int, string> Answers { get; set; }

        [Range(1, 3600)]
        public int TimeSpentSeconds { get; set; } = 300;
    }

    /// <summary>
    /// Модель для отображения деталей результата
    /// </summary>
    public class StudentResultDetail
    {
        public int Id { get; set; }
        public string StudentName { get; set; }
        public string StudentGroup { get; set; }
        public string LessonTitle { get; set; }
        public double Percentage { get; set; }
        public int Grade { get; set; }
        public string GradeText { get; set; }
        public string TimeSpentFormatted { get; set; }
        public DateTime CompletedDate { get; set; }
        public bool IsPassed { get; set; }
        public string PerformanceLevel { get; set; }
        public List<string> TopicsForReview { get; set; }
    }

    /// <summary>
    /// Модель для статистики по результатам
    /// </summary>
    public class ResultStatistics
    {
        public int TotalAttempts { get; set; }
        public double AverageScore { get; set; }
        public double BestScore { get; set; }
        public double WorstScore { get; set; }
        public int TotalStudents { get; set; }
        public double PassRate { get; set; } // Процент сдавших
        public double AverageTimeSpent { get; set; }
        public Dictionary<string, int> GradeDistribution { get; set; } // Распределение оценок
    }
}