using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Stage0
{
    partial class Program
    {
        static partial void Welcome5988()
        {
            Console.WriteLine("enter new name");
            string userName = Console.ReadLine()!;
            Console.WriteLine($"{userName}, welcome to my first application");
            Console.ReadKey();
        }
    }
}
