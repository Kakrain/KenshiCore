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
            Register("--open", "<mod1.mod,mod2.mod> Open the selected mods", args => { BaseService.OpenModDirectories(string.Join(" ", args).Split(',').ToList()); return Task.FromResult(0); });
            Register("--toggle", "<toggle_name> <true|false> Set a toggle value", args =>
            {
                if (args.Length != 2)
                {
                    Console.Error.WriteLine("Usage: --toggle <toggle_name> <true|false>");
                    Console.WriteLine("Available toggles:");
                    foreach (var togglekey in CoreUtils.GetToggleKeys())
                        Console.WriteLine($"  {togglekey}");
                    return Task.FromResult(1);
                }
                string key = args[0];
                if (!bool.TryParse(args[1], out bool value))
                {
                    Console.Error.WriteLine("Value must be 'true' or 'false'");
                    return Task.FromResult(1);
                }
                CoreUtils.SetToggle(key, value);
                Console.WriteLine($"Toggle '{key}' set to {value}");
                return Task.FromResult(0);
            });
        
        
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
        public async Task<int> RunCommands(string[] args)
        {
            if (args.Length == 0) { PrintHelp(); return 1; }

            var groups = new List<string[]>();
            int start = 0;
            for (int i = 1; i <= args.Length; i++)
                if (i == args.Length || args[i].StartsWith("--"))
                {
                    groups.Add(args[start..i]);
                    start = i;
                }

            foreach (var group in groups)
            {
                int code = await RunSingle(group);
                if (code != 0) return code;
            }
            return 0;
        }


        public async Task<int> RunSingle(string[] args)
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
