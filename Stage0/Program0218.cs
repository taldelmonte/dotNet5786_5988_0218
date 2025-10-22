namespace Stage0;
partial class Program
{
    private static void Main(string[] args)
    {
        WelcomeXXX();
        Console.ReadKey();
    }
    static partial void WelcomeYYY();

    private static void WelcomeXXX()
    {
        Console.WriteLine("enter new name");
        string userName = Console.ReadLine()!;
        Console.WriteLine($"{userName}, welcome to my first application");
        Console.ReadKey();
    }
}