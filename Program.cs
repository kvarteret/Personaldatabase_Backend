using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using KvarteretBackend.Models;
using Microsoft.AspNetCore.Hosting;

namespace KvarteretBackend
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var host = new WebHostBuilder()
                .UseKestrel()
                .UseContentRoot(Directory.GetCurrentDirectory())
                .UseIISIntegration()
                .UseStartup<Startup>()
                .Build();

            host.Run(); 
            
            /*
            using (var context = new KvarteretDBContext())

            { 
                context.Database.EnsureCreated();

                Personal test = new Personal("John", "Doe", "John Doe", null, "john.doe@random.com", null, "m", null, "John Doe Street 1", null, "45352515", DateTime.Now);
                context.Add(test);
                context.SaveChanges();

                var personals = context.Personal.ToList();
                foreach (var personal in personals) {
                    Console.WriteLine(personal.id);
                }
            }
            */

        }
    }
}
