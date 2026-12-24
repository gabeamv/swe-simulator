/// <summary>The words of the story and of the ledger. The scene builder copies them onto the Hud and the Ledger page.</summary>
public static class NightText
{
    public static readonly string[] Story =
    {
        "For six years you kept the servers running for the people on Marrow Lane.\nYou never asked what the numbers were for.",
        "Tonight a rival crew walked in. They call themselves the Tollmen.\nYou were out on the fire stairs, getting some air. You heard all of it.",
        "Eleven people worked on that floor.\nOne of them got home.",
        "You still have a copy of the ledger.\nThey know that. And they have your address."
    };

    // Fourteen lines at most, about 55 characters each, so they fit on the monitor.
    public static readonly string[] LedgerParts =
    {
@"# marrow lane, private ledger, part 1 of 3
# kept by: nobody. remember that.
account   harbour_office       opened by 'uncle'
  in      41,200               crates, no papers
  in      18,750               same crates, sold back
  out     6,000                night watchman, monthly
account   laundry_on_fifth
  in      92,300               two washing machines
  out     88,000               to harbour_office
note      the watchman has started asking for more
note      tollmen want a share of the harbour
  out     0                    we said no",

@"# part 2 of 3, people
payroll   warehouse, 4 men     in cash
payroll   front desk, 2        they think it is freight
payroll   systems, 1           the one who fixes things
  memo    never met him. never late. pays his taxes.
  memo    if this goes wrong he has the only backup
gifts     harbour inspector    a boat
gifts     councillor, east     another boat
debt      tollmen              220,000, disputed
  memo    they gave us until friday
  memo    it is friday",

@"# part 3 of 3, where the proof is
box 114   central station      photographs, all originals
box 115   central station      the harbour contracts
key       taped under the third bench, platform 2
names     tollmen, full list   see next lines
  1       runs it from the toll house on the bridge
  2       drives the black car
  3       wears the mask with the longest mark
  4       has a cousin at the phone company
route     bridge, ring road, your street
  memo    if you are reading this, send it to wren
  memo    and lock your doors"
    };
}
