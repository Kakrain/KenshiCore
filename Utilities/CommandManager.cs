using KenshiCore.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KenshiCore.Utilities
{
   

    public class CommandManager<TService> where TService : BaseService
    {
        private record Command(string Description, Func<string[], Task<int>> Run);

        private readonly Dictionary<string, Command> commands = new(StringComparer.OrdinalIgnoreCase);
        private readonly Lazy<TService> service;
        public CommandManager(Func<TService> factory)
        {
            service = new Lazy<TService>(() =>
            {
                var s = factory();
                s.initializeService();
                return s;
            });

            Register("--help", "Show all available commands", _ => { PrintHelp(); return Task.FromResult(0); });
        }

        public void Register(string name, string description, Func<string[], Task<int>> callback) => commands[name] = new Command(description, callback);
        public void Register(string name,string description, Func<TService, string[], Task<int>> callback)
        {
            commands[name] = new Command(description, args=>callback(service.Value, args));
        }
        private void PrintHelp()
        {
            Console.WriteLine("Available commands:");
            foreach (var (name, cmd) in commands.OrderBy(c => c.Key))
                Console.WriteLine($"  {name,-14} {cmd.Description}");
        }
        public async Task<int> RunCommand(string[] args)
        {
            if (args.Length == 0) { PrintHelp(); return 1; }


            if (!commands.TryGetValue(args[0], out var cmd))
            {
                Console.Error.WriteLine($"Unknown command: {args[0]}");
                PrintHelp();
                return 1;
            }
            try { return await cmd.Run(args[1..]); }
            catch (InvalidOperationException ex)   // from initializeService(), e.g. Kenshi path not found
            {
                Console.Error.WriteLine(ex.Message);
                return 1;
            }
        }
    }
}
