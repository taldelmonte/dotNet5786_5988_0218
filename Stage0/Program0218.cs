namespace Stage0;
partial class Program
{
    private static void Main(string[] args)
    {
        Welcome0218();
        Console.ReadKey();
    }
    static partial void Welcome5988();

    private static void Welcome0218()
    {
        Console.WriteLine("enter new name");
        string userName = Console.ReadLine()!;
        Console.WriteLine($"{userName}, welcome to my first application");
        Console.ReadKey();
    }
}