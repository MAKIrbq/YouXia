using System.IO;

class Demo
{
    public static void Main()
    {
        File.WriteAllText("ok.txt", Directory.GetCurrentDirectory());
    }
}
