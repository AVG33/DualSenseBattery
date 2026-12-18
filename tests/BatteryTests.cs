using System;
class Test
{
    static Reading Sim(int raw, bool bt)
    {
        byte[] data = new byte[bt ? 78 : 64];
        data[0] = (byte)(bt ? 49 : 1);
        data[bt ? 54 : 53] = (byte)raw;
        return Reading.Parse(data, data.Length, bt);
    }
    static int count = 0;
    static void Check(bool ok)
    {
        if (!ok)
            throw new Exception("Test " + count);
        count++;
    }
    static void Main()
    {
        foreach (bool bt in new[] { true, false })
        {
            Check(Sim(7, bt).Percent == 75 && !Sim(7, bt).Charging);
            Check(Sim(23, bt).Percent == 75 && Sim(23, bt).Charging);
            Check(Sim(0, bt).Percent == 5 && Sim(0, bt).Low);
            Check(Sim(0x20, bt).Percent == 100 && !Sim(0x20, bt).Charging);
            Check(Sim(0x1a, bt).Percent == 100 && Sim(0x1a, bt).Charging);
            Check(Sim(0x0c, bt).Percent < 0 && Sim(0xf0, bt).Percent < 0);
            Check(Sim(0xb0, bt).Percent < 0 && Sim(0xa0, bt).Percent < 0);
            Check(Reading.Parse(new byte[] { 1, 0 }, 2, bt) == null);
            Check(Reading.Parse(new byte[] { 1, 0 }, 78, bt) == null);
        }
        byte[] simple = new byte[78];
        simple[0] = 1;
        Check(Reading.Parse(simple, 78, true) == null);
        Console.WriteLine(count + " passed");
    }
}
