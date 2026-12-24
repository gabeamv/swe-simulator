using System;
using UnityEngine;

/// <summary>One job on the board. The numbers for the three jobs are edited on the Game object in the scene.</summary>
[Serializable]
public class Contract
{
    public string title;
    public string client;
    public string size;            // "Small", "Medium", "Large"
    public string fileName;
    [TextArea] public string blurb;
    public int pay = 120;
    [Tooltip("Seconds you can take before the client starts to grumble.")]
    public float timeBudget = 110f;
    [Tooltip("Seconds between bugs, on average.")]
    public float bugInterval = 14f;
    [Tooltip("One test per block of code (blocks are separated by empty lines).")]
    public string[] testNames;
    [TextArea(8, 60)] public string code;

    [NonSerialized] public bool finished;
    [NonSerialized] public int stars;
}

/// <summary>The three starting jobs. The scene builder copies these onto the Game object.</summary>
public static class ContractLibrary
{
    public static Contract[] CreateDefaults()
    {
        return new[]
        {
            new Contract
            {
                title = "Opening hours sign", client = "Old Mill Bakery", size = "Small", fileName = "openingHours.js",
                blurb = "Our website says we are open at 3 am. We are not. Please tidy it up.",
                pay = 140, timeBudget = 110f, bugInterval = 13f,
                testNames = new[] { "knows today's hours", "is closed on Mondays", "writes a friendly sign" },
                code =
@"// Works out what the shop sign should say.
const hours = loadHours(""bakery"");
const today = new Date().getDay();
const open = hours[today].open;
const close = hours[today].close;

function isOpen(now) {
  if (today === MONDAY) return false;
  const minutes = toMinutes(now);
  return minutes >= open && minutes < close;
}

function signText(now) {
  if (isOpen(now)) {
    return ""Come in, bread is warm!"";
  }
  const next = nextOpening(hours, today);
  return ""Back at "" + formatTime(next);
}"
            },
            new Contract
            {
                title = "Garden watering timer", client = "Fernhollow Allotments", size = "Medium", fileName = "sprinkler.js",
                blurb = "The sprinklers run in the rain. The last developer moved to the coast.",
                pay = 280, timeBudget = 150f, bugInterval = 12f,
                testNames = new[] { "reads every sensor", "skips rainy days", "waters dry beds only", "never floods a bed", "reports to the gardener" },
                code =
@"// Decides which garden beds need water today.
const beds = loadBeds(""north-field"");
const forecast = getForecast({ days: 2 });
const DRY = 0.35;
const MAX_LITRES = 40;

function readMoisture(bed) {
  const samples = bed.sensors.map(s => s.read());
  return average(samples);
}

function rainExpected() {
  const chance = forecast[0].rainChance;
  return chance > 0.6 || isRaining();
}

function litresFor(bed) {
  const missing = DRY - readMoisture(bed);
  const litres = missing * bed.area * 10;
  return clamp(litres, 0, MAX_LITRES);
}

function waterBeds() {
  if (rainExpected()) return [];
  const thirsty = beds.filter(isDry);
  for (const bed of thirsty) {
    valve.open(bed.id, litresFor(bed));
    log(""Watered "" + bed.name);
  }
  return thirsty;
}"
            },
            new Contract
            {
                title = "Ferry booking engine", client = "Saltmarsh Ferries", size = "Large", fileName = "bookings.js",
                blurb = "We sold 90 tickets for a boat with 60 seats. Summer starts on Friday.",
                pay = 460, timeBudget = 210f, bugInterval = 11f,
                testNames = new[] { "loads the timetable", "counts free seats", "refuses a full boat", "prices children fairly", "gives group discounts", "books and confirms", "refunds cancellations" },
                code =
@"// Sells seats on the island ferry. Not too many.
const timetable = loadTimetable(""summer"");
const SEATS = 60;
const CHILD_RATE = 0.5;
const GROUP_SIZE = 8;

function seatsLeft(sailing) {
  const sold = sailing.tickets.length;
  return SEATS - sold - sailing.reserved;
}

function canBook(sailing, party) {
  if (sailing.departed) return false;
  if (sailing.cancelled) return false;
  return seatsLeft(sailing) >= party.length;
}

function farePerPerson(sailing, person) {
  const base = sailing.price;
  if (person.age < 5) return 0;
  if (person.age < 16) return base * CHILD_RATE;
  return base;
}

function totalFare(sailing, party) {
  const fares = party.map(p => farePerPerson(sailing, p));
  let total = sum(fares);
  if (party.length >= GROUP_SIZE) {
    total = total * 0.9;
  }
  return roundToPence(total);
}

function book(sailing, party) {
  if (!canBook(sailing, party)) {
    return { ok: false, reason: ""Boat is full"" };
  }
  const receipt = charge(totalFare(sailing, party));
  sailing.tickets.push(...party);
  return { ok: true, receipt: receipt };
}

function cancel(booking) {
  const hours = hoursUntil(booking.sailing);
  const share = hours > 24 ? 1.0 : 0.5;
  return refund(booking.receipt, share);
}"
            }
        };
    }
}
