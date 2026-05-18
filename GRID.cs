public class MemberInfo
{
    public string Original { get; set; }
    public string NumberPart { get; set; }   // e.g. "45-46" or "46"
    public string Suffix { get; set; }       // e.g. "KK-JJ"

    public bool IsRange => NumberPart.Contains("-");
    public int StartNumber { get; set; }
    public int EndNumber { get; set; }
    public Design part { get; set; }

    public double Length { get; set; } // assign from your geometry
    public Design memberinfo { get; set; } // assign from your geometry

    public static MemberInfo Parse(string input, double length, Design part = null)
    {
        var parts = input.Split('/');

        var numberPart = parts[0];
        var suffix = parts.Length > 1 ? parts[1] : "";

        int start, end;

        if (numberPart.Contains("-"))
        {
            var nums = numberPart.Split('-');
            start = int.Parse(nums[0]);
            end = int.Parse(nums[1]);
        }
        else
        {
            start = end = int.Parse(numberPart);
        }

        return new MemberInfo
        {
            Original = input,
            NumberPart = numberPart,
            Suffix = suffix,
            StartNumber = start,
            EndNumber = end,
            Length = length,
            part = part
        };
    }
}