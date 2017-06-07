using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
<<<<<<< HEAD
=======
using KvarteretBackend.Models;
>>>>>>> 8d562109c86983148585c7b100404005bd14b676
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

<<<<<<< HEAD
            host.Run();
=======
            host.Run(); 
>>>>>>> 8d562109c86983148585c7b100404005bd14b676
        }
    }
}
