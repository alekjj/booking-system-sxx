using System;
using System.Collections.Generic;
using System.Linq;

// =====================================================
// KONSOLGRÄNSSNITT OCH FÖRBEREDDA SCENARIER
// =====================================================

// Skapa lagringen och tjänsterna.
var registry = new RentalRegistry();
var availabilityService = new AvailabilityService();

var bookingService = new BookingService(
    registry,
    availabilityService);

// Förbered företag och utrustning.
// Inloggning och registrering ingår inte i denna del.
var company = new Company(
    Guid.NewGuid(),
    "Svenssons Bygg AB");

var model = new EquipmentModel(
    Guid.NewGuid(),
    "Golvslip");

var item = new EquipmentItem(
    "GS-001",
    model.Id,
    isBlocked: false);

registry.AddItem(item);

// Välj nästa måndag så att perioden ligger i framtiden.
// Periodvalidering förutsätts vara utförd före bokningen.
var startDate = DateOnly.FromDateTime(DateTime.Today).AddDays(1);

while (startDate.DayOfWeek != DayOfWeek.Monday)
{
    startDate = startDate.AddDays(1);
}

var period = new RentalPeriod(
    startDate,
    startDate.AddDays(2));

// Priset förutsätts redan ha beräknats och visats.
decimal agreedTotalPrice = 1500m;

Console.WriteLine("BOKA UTRUSTNING");
Console.WriteLine("==============================");
Console.WriteLine($"Företag: {company.Name}");
Console.WriteLine($"Modell: {model.Name}");
Console.WriteLine(
    $"Period: {period.Start:yyyy-MM-dd} – {period.End:yyyy-MM-dd}");

// -----------------------------------------------------
// Scenario 1: huvudflödet
// -----------------------------------------------------

Console.WriteLine("\nSCENARIO 1: Ett exemplar är ledigt.");

var firstResult = bookingService.Book(
    company,
    model,
    period,
    agreedTotalPrice);

DisplayResult(firstResult);

// -----------------------------------------------------
// Scenario 2: det alternativa flödet
// -----------------------------------------------------

Console.WriteLine("\nSCENARIO 2: Exemplaret är redan upptaget.");
Console.WriteLine("Ett nytt bokningsförsök görs för samma period.");

int bookingCountBeforeAttempt = registry.BookingCount;

var secondResult = bookingService.Book(
    company,
    model,
    period,
    agreedTotalPrice);

DisplayResult(secondResult);

// -----------------------------------------------------
// Enkel verifiering av resultaten
// -----------------------------------------------------

bool mainFlowPassed =
    firstResult.Success &&
    firstResult.Booking is { } savedBooking &&
    savedBooking.Company.Id == company.Id &&
    savedBooking.Model.Id == model.Id &&
    savedBooking.Item.InventoryNumber == item.InventoryNumber &&
    savedBooking.Period == period &&
    savedBooking.TotalPrice == agreedTotalPrice &&
    savedBooking.BookingNumber != Guid.Empty &&
    registry.BookingNumberExists(savedBooking.BookingNumber);

bool alternativeFlowPassed =
    !secondResult.Success &&
    secondResult.Booking is null &&
    !string.IsNullOrWhiteSpace(secondResult.Message) &&
    registry.BookingCount == bookingCountBeforeAttempt &&
    registry.BookingCount == 1;

Console.WriteLine("\nVERIFIERING");
Console.WriteLine("==============================");

Console.WriteLine(
    $"Huvudflöde: {(mainFlowPassed ? "GODKÄNT" : "UNDERKÄNT")}");

Console.WriteLine(
    $"Alternativt flöde: " +
    $"{(alternativeFlowPassed ? "GODKÄNT" : "UNDERKÄNT")}");

Console.WriteLine(
    $"Antal sparade bokningar: {registry.BookingCount}");

// Visa bokningsbekräftelse eller felbesked.
static void DisplayResult(BookingResult result)
{
    if (!result.Success || result.Booking is null)
    {
        Console.WriteLine($"Bokningen nekades: {result.Message}");
        return;
    }

    var booking = result.Booking;

    Console.WriteLine("\nBOKNINGSBEKRÄFTELSE");
    Console.WriteLine($"Bokningsnummer: {booking.BookingNumber}");
    Console.WriteLine($"Företag: {booking.Company.Name}");
    Console.WriteLine($"Modell: {booking.Model.Name}");
    Console.WriteLine($"Från: {booking.Period.Start:yyyy-MM-dd}");
    Console.WriteLine($"Till: {booking.Period.End:yyyy-MM-dd}");
    Console.WriteLine(
        $"Överenskommet totalpris: {booking.TotalPrice:F2} kr");
}

// =====================================================
// VERKSAMHETSOBJEKT
// =====================================================

// Företaget som bokningen tillhör.
public record Company(Guid Id, string Name);

// Modellen som kunden väljer.
public record EquipmentModel(Guid Id, string Name);

// Hyresperioden innehåller både start- och slutdag.
public record RentalPeriod(DateOnly Start, DateOnly End);

// Ett fysiskt exemplar av en utrustningsmodell.
public class EquipmentItem
{
    public string InventoryNumber { get; }
    public Guid ModelId { get; }
    public bool IsBlocked { get; }

    public EquipmentItem(
        string inventoryNumber,
        Guid modelId,
        bool isBlocked)
    {
        InventoryNumber = inventoryNumber;
        ModelId = modelId;
        IsBlocked = isBlocked;
    }
}

// En sparad bokning utgör reservationen.
public class Booking
{
    public Guid BookingNumber { get; }
    public Company Company { get; }
    public EquipmentModel Model { get; }
    public EquipmentItem Item { get; }
    public RentalPeriod Period { get; }

    // Det överenskomna priset sparas som ett eget värde.
    // Det hämtas inte på nytt från utrustningsmodellen.
    public decimal TotalPrice { get; }

    public Booking(
        Guid bookingNumber,
        Company company,
        EquipmentModel model,
        EquipmentItem item,
        RentalPeriod period,
        decimal totalPrice)
    {
        BookingNumber = bookingNumber;
        Company = company;
        Model = model;
        Item = item;
        Period = period;
        TotalPrice = totalPrice;
    }
}

// Vid misslyckande saknas bokningsobjektet.
public record BookingResult(
    bool Success,
    string Message,
    Booking? Booking);

// =====================================================
// LAGRING I MINNET
// =====================================================

public class RentalRegistry
{
    private readonly List<EquipmentItem> _items = new();
    private readonly List<Booking> _bookings = new();

    public int BookingCount => _bookings.Count;

    public void AddItem(EquipmentItem item)
    {
        _items.Add(item);
    }

    public IReadOnlyList<EquipmentItem> GetItems(Guid modelId)
    {
        return _items
            .Where(item => item.ModelId == modelId)
            .ToList();
    }

    public IReadOnlyList<Booking> GetActiveBookings(
        IReadOnlyList<EquipmentItem> items)
    {
        var inventoryNumbers = items
            .Select(item => item.InventoryNumber)
            .ToHashSet();

        // Alla sparade bokningar räknas som aktiva här.
        // Avbokning och avslutade uthyrningar ingår inte.
        return _bookings
            .Where(booking => inventoryNumbers.Contains(
                booking.Item.InventoryNumber))
            .ToList();
    }

    public bool BookingNumberExists(Guid bookingNumber)
    {
        return _bookings.Any(
            booking => booking.BookingNumber == bookingNumber);
    }

    public void Save(Booking booking)
    {
        _bookings.Add(booking);
    }
}

// =====================================================
// TILLGÄNGLIGHETSKONTROLL
// =====================================================

public class AvailabilityService
{
    public EquipmentItem? FindAvailableItem(
        IReadOnlyList<EquipmentItem> items,
        IReadOnlyList<Booking> bookings,
        RentalPeriod requestedPeriod)
    {
        foreach (var item in items)
        {
            // Ett spärrat exemplar får inte bokas.
            if (item.IsBlocked)
            {
                continue;
            }

            var itemBookings = bookings.Where(
                booking =>
                    booking.Item.InventoryNumber ==
                    item.InventoryNumber);

            bool hasConflict = itemBookings.Any(
                booking => PeriodsConflict(
                    requestedPeriod,
                    booking.Period));

            if (!hasConflict)
            {
                return item;
            }
        }

        // Inget exemplar klarade tillgänglighetskontrollen.
        return null;
    }

    private static bool PeriodsConflict(
        RentalPeriod requested,
        RentalPeriod existing)
    {
        // Den nya perioden kan ligga efter befintlig bokning.
        bool isAfter =
            requested.Start >= NextOpenDayAfter(existing.End);

        // Den nya perioden kan också ligga före en senare bokning.
        bool isBefore =
            existing.Start >= NextOpenDayAfter(requested.End);

        // Om perioden varken ligger tillräckligt före eller efter
        // finns en konflikt.
        return !isAfter && !isBefore;
    }

    private static DateOnly NextOpenDayAfter(DateOnly lastRentalDay)
    {
        var date = lastRentalDay.AddDays(1);

        // Måndag–fredag räknas som öppetdagar.
        while (date.DayOfWeek == DayOfWeek.Saturday ||
               date.DayOfWeek == DayOfWeek.Sunday)
        {
            date = date.AddDays(1);
        }

        return date;
    }
}

// =====================================================
// BOKNINGSTJÄNST
// =====================================================

public class BookingService
{
    private readonly RentalRegistry _registry;
    private readonly AvailabilityService _availabilityService;

    public BookingService(
        RentalRegistry registry,
        AvailabilityService availabilityService)
    {
        _registry = registry;
        _availabilityService = availabilityService;
    }

    public BookingResult Book(
        Company company,
        EquipmentModel model,
        RentalPeriod period,
        decimal totalPrice)
    {
        // Hämta exemplar av den valda modellen.
        var items = _registry.GetItems(model.Id);

        // Hämta deras befintliga bokningar.
        var activeBookings = _registry.GetActiveBookings(items);

        // Kontrollera tillgängligheten vid bekräftelsen.
        var availableItem =
            _availabilityService.FindAvailableItem(
                items,
                activeBookings,
                period);

        if (availableItem is null)
        {
            // Ingen bokning skapas eller sparas.
            return new BookingResult(
                false,
                "Inget exemplar av vald modell är tillgängligt " +
                "för perioden.",
                null);
        }

        var bookingNumber = CreateUniqueBookingNumber();

        var booking = new Booking(
            bookingNumber,
            company,
            model,
            availableItem,
            period,
            totalPrice);

        // När bokningen sparas reserveras exemplaret.
        _registry.Save(booking);

        return new BookingResult(
            true,
            "Bokningen har skapats.",
            booking);
    }

    private Guid CreateUniqueBookingNumber()
    {
        Guid number;

        do
        {
            number = Guid.NewGuid();
        }
        while (_registry.BookingNumberExists(number));

        return number;
    }
}