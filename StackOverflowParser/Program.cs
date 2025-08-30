using StackOverflowParser;
using System;
using System.Data.Odbc;
using System.IO;

class Program
{
    static void Main(string[] args)
    {
        Console.WriteLine("CAINE Brain - Stack Overflow Knowledge Base Upload");
        Console.WriteLine("=================================================");

        var processor = new StackOverflowProcessor();

        try
        {
            Console.WriteLine("Debug: Starting...");
            Console.WriteLine("Debug: About to call ProcessAllStackExchangeData");

            processor.ProcessAllStackExchangeData(@"D:\");

            Console.WriteLine("Debug: ProcessAllStackExchangeData completed");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"ERROR: {ex.Message}");
            Console.WriteLine($"STACK TRACE: {ex.StackTrace}");
        }

        Console.WriteLine("Debug: About to wait for key press");
        Console.ReadKey();
    }
}