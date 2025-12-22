using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MvcEnglishListening.Data;
using MvcEnglishListening.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace MvcEnglishListening.Data
{
    public static class SeedData
    {
        public static void Initialize(IServiceProvider serviceProvider)
        {
            using (var context = new MvcEnglishListeningContext(
                serviceProvider.GetRequiredService<DbContextOptions<MvcEnglishListeningContext>>()))
            {
                // Проверяем, есть ли уже данные
                if (context.AudioLessons.Any())
                {
                    Console.WriteLine("База данных уже заполнена");
                    return;
                }

                Console.WriteLine("Заполнение базы данных тестовыми данными...");

                // Создаем словари для всех уроков
                var oilDrillingVocab = new Dictionary<string, string>
                {
                    { "drill bit", "буровая коронка" },
                    { "derrick", "буровая вышка" },
                    { "mud", "буровой раствор" },
                    { "casing", "обсадная труба" },
                    { "reservoir", "нефтяной пласт" }
                };

                var safetyVocab = new Dictionary<string, string>
                {
                    { "PPE", "средства индивидуальной защиты" },
                    { "H2S", "сероводород" },
                    { "emergency drill", "учение по чрезвычайной ситуации" },
                    { "lifeboat", "спасательная шлюпка" },
                    { "gas detector", "газоанализатор" }
                };

                var maintenanceVocab = new Dictionary<string, string>
                {
                    { "corrosion", "коррозия" },
                    { "inspection", "инспекция" },
                    { "pipeline", "трубопровод" },
                    { "leak", "утечка" },
                    { "maintenance", "техническое обслуживание" }
                };

                // Создаем уроки с ЗАПОЛНЕННЫМ VocabularyJson
                var lessons = new[]
                {
                    new AudioLesson
                    {
                        Title = "Introduction to Oil Drilling",
                        Description = "Основные принципы и процессы бурения нефтяных скважин",
                        Category = "Drilling Operations",
                        Level = DifficultyLevel.Beginner,
                        AudioFilePath = "/audio/oil-drilling-intro.mp3",
                        Transcript = "Oil drilling is the process of extracting petroleum from underground reservoirs...",
                        VocabularyJson = JsonSerializer.Serialize(oilDrillingVocab), // ЗАПОЛНЕНО!
                        DurationSeconds = 180,
                        CreatedDate = DateTime.Now.AddDays(-10)
                    },
                    new AudioLesson
                    {
                        Title = "Offshore Platform Safety",
                        Description = "Меры безопасности на морских нефтяных платформах",
                        Category = "Safety Procedures",
                        Level = DifficultyLevel.Intermediate,
                        AudioFilePath = "/audio/offshore-safety.mp3",
                        Transcript = "Working on an offshore platform requires strict adherence to safety protocols...",
                        VocabularyJson = JsonSerializer.Serialize(safetyVocab), // ЗАПОЛНЕНО!
                        DurationSeconds = 240,
                        CreatedDate = DateTime.Now.AddDays(-7)
                    },
                    new AudioLesson
                    {
                        Title = "Pipeline Maintenance",
                        Description = "Техническое обслуживание и ремонт трубопроводов",
                        Category = "Maintenance",
                        Level = DifficultyLevel.Advanced,
                        AudioFilePath = "/audio/pipeline-maintenance.mp3",
                        Transcript = "Regular pipeline maintenance is crucial for preventing leaks and ensuring efficient transport...",
                        VocabularyJson = JsonSerializer.Serialize(maintenanceVocab), // ЗАПОЛНЕНО!
                        DurationSeconds = 300,
                        CreatedDate = DateTime.Now.AddDays(-5)
                    }
                };

                context.AudioLessons.AddRange(lessons);
                context.SaveChanges();

                // Создаем вопросы с ЗАПОЛНЕННЫМИ полями
                var questions = new List<Question>();

                // Вопросы для первого урока
                questions.Add(new Question
                {
                    AudioLessonId = lessons[0].Id,
                    QuestionText = "What is the main purpose of drilling mud?",
                    Type = QuestionType.MultipleChoice,
                    OptionsJson = JsonSerializer.Serialize(new List<string>
                    {
                        "To cool the drill bit and carry cuttings to the surface",
                        "To lubricate the drill string",
                        "To seal the wellbore",
                        "All of the above"
                    }), // ЗАПОЛНЕНО!
                    CorrectAnswer = "To cool the drill bit and carry cuttings to the surface",
                    Explanation = "Drilling mud serves multiple purposes including cooling, lubrication, and cuttings removal.",
                    Points = 2,
                    AudioTimestamp = 45
                });

                questions.Add(new Question
                {
                    AudioLessonId = lessons[0].Id,
                    QuestionText = "A derrick is used to support the drilling equipment. True or False?",
                    Type = QuestionType.TrueFalse,
                    OptionsJson = "[]", // ЗАПОЛНЕНО (пустой массив)!
                    CorrectAnswer = "True",
                    Explanation = "The derrick is the structural frame that supports the drilling equipment.",
                    Points = 1,
                    AudioTimestamp = 90
                });

                // Вопросы для второго урока
                questions.Add(new Question
                {
                    AudioLessonId = lessons[1].Id,
                    QuestionText = "What does PPE stand for in offshore safety?",
                    Type = QuestionType.FillBlank,
                    OptionsJson = "[]", // ЗАПОЛНЕНО!
                    CorrectAnswer = "Personal Protective Equipment",
                    Explanation = "PPE includes helmets, gloves, safety glasses, and other protective gear.",
                    Points = 2,
                    AudioTimestamp = 60
                });

                questions.Add(new Question
                {
                    AudioLessonId = lessons[1].Id,
                    QuestionText = "Describe the purpose of regular emergency drills on offshore platforms.",
                    Type = QuestionType.OpenEnded,
                    OptionsJson = "[]", // ЗАПОЛНЕНО!
                    CorrectAnswer = "preparation, response, safety, procedure",
                    Explanation = "Regular drills ensure that all personnel know how to respond effectively in emergencies.",
                    Points = 3,
                    AudioTimestamp = 150
                });

                // Вопросы для третьего урока
                questions.Add(new Question
                {
                    AudioLessonId = lessons[2].Id,
                    QuestionText = "What are the two main methods of pipeline inspection mentioned?",
                    Type = QuestionType.MultipleChoice,
                    OptionsJson = JsonSerializer.Serialize(new List<string>
                    {
                        "Visual inspection and pressure testing",
                        "Ultrasonic testing and magnetic flux leakage",
                        "X-ray and gamma ray scanning",
                        "Chemical analysis and flow measurement"
                    }), // ЗАПОЛНЕНО!
                    CorrectAnswer = "Ultrasonic testing and magnetic flux leakage",
                    Explanation = "These non-destructive testing methods help detect corrosion and defects.",
                    Points = 3,
                    AudioTimestamp = 120
                });

                context.Questions.AddRange(questions);
                context.SaveChanges();

                // Создаем результаты студентов с ЗАПОЛНЕННЫМИ полями
                var studentResults = new[]
                {
                    new StudentResult
                    {
                        AudioLessonId = lessons[0].Id,
                        StudentId = "STU001",
                        StudentName = "Иван Петров",
                        StudentGroup = "НГ-21-01",
                        AnswersJson = JsonSerializer.Serialize(new Dictionary<int, string>
                        {
                            { questions[0].Id, "To cool the drill bit and carry cuttings to the surface" },
                            { questions[1].Id, "True" }
                        }), // ЗАПОЛНЕНО!
                        TotalScore = 3.0,
                        MaxPossibleScore = 3.0,
                        Percentage = 100.0,
                        TimeSpentSeconds = 350,
                        CompletedDate = DateTime.Now.AddDays(-2),
                        DifficultQuestionsJson = "[]" // ЗАПОЛНЕНО!
                    },
                    new StudentResult
                    {
                        AudioLessonId = lessons[1].Id,
                        StudentId = "STU002",
                        StudentName = "Мария Сидорова",
                        StudentGroup = "НГ-21-02",
                        AnswersJson = JsonSerializer.Serialize(new Dictionary<int, string>
                        {
                            { questions[2].Id, "Personal Protective Equipment" },
                            { questions[3].Id, "To prepare workers for emergency situations" }
                        }), // ЗАПОЛНЕНО!
                        TotalScore = 5.0,
                        MaxPossibleScore = 5.0,
                        Percentage = 100.0,
                        TimeSpentSeconds = 420,
                        CompletedDate = DateTime.Now.AddDays(-1),
                        DifficultQuestionsJson = "[]" // ЗАПОЛНЕНО!
                    }
                };

                context.StudentResults.AddRange(studentResults);
                context.SaveChanges();

                Console.WriteLine("База данных успешно заполнена тестовыми данными!");
            }
        }
    }
}