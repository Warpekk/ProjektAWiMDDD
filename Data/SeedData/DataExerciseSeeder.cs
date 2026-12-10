
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ProjektAWiMDDD.Models;
using ProjektAWiMDDD.Models.Enums;

namespace ProjektAWiMDDD.Data
{
    public static class ExerciseSeeder
    {
        public static async Task SeedAsync(AppDbContext db)
        {
            var filePath = Path.Combine(
                AppContext.BaseDirectory,
                "Data",
                "SeedData",
                "exercises.json"
            );

            if (!File.Exists(filePath))
                throw new FileNotFoundException(
                    "Nie znaleziono pliku exercises.json.",
                    filePath
                );

            var json = await File.ReadAllTextAsync(filePath);

            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            var exercises = JsonSerializer.Deserialize<List<ExerciseSeedItem>>(
                json,
                options
            );

            if (exercises == null)
                return;

            var existingNames = await db.Exercises
                .Select(e => e.Name)
                .ToListAsync();

            var names = new HashSet<string>(
                existingNames,
                StringComparer.OrdinalIgnoreCase
            );

            var newExercises = new List<Exercise>();

            foreach (var item in exercises)
            {
                if (string.IsNullOrWhiteSpace(item.Name))
                    continue;

                var exerciseName = item.Name.Trim();

                var existingExercise = await db.Exercises
                    .FirstOrDefaultAsync(e => e.Name == exerciseName);

                if (existingExercise != null)
                {
                    
                    if (string.IsNullOrWhiteSpace(existingExercise.Description)
                        && !string.IsNullOrWhiteSpace(item.Description))
                    {
                        existingExercise.Description = item.Description;
                    }

                   
                    if (string.IsNullOrWhiteSpace(existingExercise.Equipment)
                        && !string.IsNullOrWhiteSpace(item.Equipment))
                    {
                        existingExercise.Equipment = item.Equipment;
                    }

                    continue;
                }

                if (!names.Add(exerciseName))
                    continue;

                if (!Enum.TryParse<MuscleGroup>(
                    item.MuscleGroup,
                    true,
                    out var muscleGroup))
                {
                    throw new Exception(
                        $"Nieprawidłowa grupa mięśniowa: {item.MuscleGroup}"
                    );
                }

                newExercises.Add(new Exercise
                {
                    Name = exerciseName,
                    Description = item.Description,
                    MuscleGroup = muscleGroup,
                    Equipment = item.Equipment
                });
            }

            if (newExercises.Count > 0)
            {
                db.Exercises.AddRange(newExercises);
                await db.SaveChangesAsync();
            }
        }

        private class ExerciseSeedItem
        {
            public string Name { get; set; } = "";
            public string? Description { get; set; }
            public string MuscleGroup { get; set; } = "";
            public string? Equipment { get; set; }
        }
    }
}
