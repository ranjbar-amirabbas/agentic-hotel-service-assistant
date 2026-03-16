using HotelGuestAgenticSupportPlatform.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace HotelGuestAgenticSupportPlatform.Persistence;

public sealed class HotelDbSeeder(HotelDbContext dbContext, ILogger<HotelDbSeeder> logger)
{
    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        await dbContext.Database.EnsureCreatedAsync(cancellationToken);

        if (!await dbContext.Rooms.AnyAsync(cancellationToken))
        {
            var rooms = Enumerable.Range(1, 10)
                .SelectMany(
                    floor => Enumerable.Range(1, 12),
                    (floor, room) => new Room
                    {
                        Id = Guid.NewGuid(),
                        Number = $"{floor}{room:D2}",
                        FloorLabel = floor.ToString(),
                        IsOccupied = room <= 8,
                        CreatedAtUtc = DateTime.UtcNow
                    })
                .ToList();

            dbContext.Rooms.AddRange(rooms);
        }

        if (!await dbContext.Guests.AnyAsync(cancellationToken))
        {
            dbContext.Guests.AddRange(
                new Guest
                {
                    Id = Guid.Parse("b092d8ed-b7fe-4bad-bb13-e22df65f43bc"),
                    ExternalReference = "GUEST-1001",
                    FullName = "Jordan Lee",
                    PreferredLanguage = "en",
                    CreatedAtUtc = DateTime.UtcNow
                },
                new Guest
                {
                    Id = Guid.Parse("ba78f3b7-da33-4f0b-952b-fcb9ee5ffeb4"),
                    ExternalReference = "GUEST-1002",
                    FullName = "Taylor Morgan",
                    PreferredLanguage = "en",
                    CreatedAtUtc = DateTime.UtcNow
                });
        }

        if (!await dbContext.ServiceCategories.AnyAsync(cancellationToken))
        {
            var housekeeping = new ServiceCategory
            {
                Id = Guid.NewGuid(),
                Code = "HOUSEKEEPING",
                Name = "Housekeeping",
                Description = "Room refresh, towels, bedding, and extra items."
            };

            var maintenance = new ServiceCategory
            {
                Id = Guid.NewGuid(),
                Code = "MAINTENANCE",
                Name = "Maintenance",
                Description = "Room issue diagnosis and repair."
            };

            var food = new ServiceCategory
            {
                Id = Guid.NewGuid(),
                Code = "FOOD",
                Name = "Food & Beverage",
                Description = "Room service and menu questions."
            };

            var frontDesk = new ServiceCategory
            {
                Id = Guid.NewGuid(),
                Code = "FRONTDESK",
                Name = "Front Desk",
                Description = "Policies, late checkout, parking, and Wi-Fi questions."
            };

            dbContext.ServiceCategories.AddRange(housekeeping, maintenance, food, frontDesk);

            dbContext.HotelServices.AddRange(
                CreateService(housekeeping.Id, "TOWELS", "Fresh towels", "Fresh towels delivery to room.", true, true, true),
                CreateService(housekeeping.Id, "SHEETS", "Bed sheet replacement", "Replace guest bed sheets.", true, true, true),
                CreateService(housekeeping.Id, "PILLOWS", "Extra pillows", "Provide extra pillows.", true, true, true),
                CreateService(housekeeping.Id, "BLANKETS", "Extra blankets", "Provide extra blankets.", true, true, true),
                CreateService(maintenance.Id, "AC", "Air conditioning support", "Investigate room AC issues.", true, true, true),
                CreateService(maintenance.Id, "TV", "TV support", "Investigate room TV issues.", true, true, true),
                CreateService(maintenance.Id, "HOTWATER", "Hot water issue", "Investigate hot water issues.", true, true, true),
                CreateService(food.Id, "MENU", "Room service menu", "Provide room service menu details.", false, true, false, new TimeOnly(11, 0), new TimeOnly(22, 0)),
                CreateService(food.Id, "BREAKFAST", "Breakfast information", "Provide breakfast hours and options.", false, true, false, new TimeOnly(6, 30), new TimeOnly(10, 30)),
                CreateService(frontDesk.Id, "LATECHECKOUT", "Late checkout request", "Submit late checkout request.", true, true, false),
                CreateService(frontDesk.Id, "WIFI", "Wi-Fi assistance", "Provide Wi-Fi details.", false, true, true),
                CreateService(frontDesk.Id, "AMENITIES", "Amenities information", "Provide gym, pool, and parking details.", false, true, true));
        }

        if (!await dbContext.MenuItems.AnyAsync(cancellationToken))
        {
            dbContext.MenuItems.AddRange(
                CreateMenuItem("Breakfast", "Classic Breakfast", "Eggs, toast, fruit, coffee.", 18m),
                CreateMenuItem("Breakfast", "Avocado Toast", "Sourdough, avocado, cherry tomatoes.", 15m),
                CreateMenuItem("Dinner", "Grilled Salmon", "Salmon with vegetables.", 29m),
                CreateMenuItem("Dinner", "Herb Chicken", "Chicken with mashed potatoes.", 24m),
                CreateMenuItem("Dinner", "Margherita Pizza", "Fresh mozzarella, basil, tomato.", 21m),
                CreateMenuItem("Dinner", "Caesar Salad", "Romaine, parmesan, croutons.", 16m),
                CreateMenuItem("Drinks", "Sparkling Water", "Chilled bottled sparkling water.", 5m),
                CreateMenuItem("Drinks", "Orange Juice", "Fresh orange juice.", 6m));
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Hotel database seeded.");
    }

    private static HotelService CreateService(
        Guid categoryId,
        string code,
        string name,
        string description,
        bool requiresRoomNumber,
        bool isAvailable,
        bool isAlwaysAvailable,
        TimeOnly? availableFrom = null,
        TimeOnly? availableUntil = null)
        => new()
        {
            Id = Guid.NewGuid(),
            ServiceCategoryId = categoryId,
            Code = code,
            Name = name,
            Description = description,
            RequiresRoomNumber = requiresRoomNumber,
            IsAvailable = isAvailable,
            IsAlwaysAvailable = isAlwaysAvailable,
            AvailableFromLocal = availableFrom,
            AvailableUntilLocal = availableUntil
        };

    private static MenuItem CreateMenuItem(string section, string name, string description, decimal price)
        => new()
        {
            Id = Guid.NewGuid(),
            Section = section,
            Name = name,
            Description = description,
            Price = price,
            IsAvailable = true,
            CreatedAtUtc = DateTime.UtcNow
        };
}
