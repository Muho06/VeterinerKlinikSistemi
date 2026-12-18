using Microsoft.AspNetCore.Identity;
using VeterinerKlinikSistemi.Models;

namespace VeterinerKlinikSistemi.Data
{
    public static class DbSeeder
    {
        public static async Task SeedAsync(IServiceProvider serviceProvider)
        {
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var context = serviceProvider.GetRequiredService<ApplicationDbContext>();

            string[] roller = { "Admin", "Veteriner", "Uye" };
            foreach (var rol in roller)
            {
                if (!await roleManager.RoleExistsAsync(rol))
                    await roleManager.CreateAsync(new IdentityRole(rol));
            }

            string adminMail = "b241210024@sakarya.edu.tr";
            if (await userManager.FindByEmailAsync(adminMail) == null)
            {
                var admin = new ApplicationUser
                {
                    UserName = adminMail,
                    Email = adminMail,
                    AdSoyad = "Muhammed İpek",
                    EmailConfirmed = true
                };

                var sonuc = await userManager.CreateAsync(admin, "sau");
                if (sonuc.Succeeded)
                    await userManager.AddToRoleAsync(admin, "Admin");
            }

            var klinik = context.Klinikler.FirstOrDefault();
            if (klinik == null)
            {
                klinik = new Klinik
                {
                    Ad = "Sakarya Merkez Veteriner Kliniği",
                    Adres = "Serdivan, Sakarya",
                    Telefon = "0264 295 00 00",
                    AcilisSaati = new TimeSpan(9, 0, 0),
                    KapanisSaati = new TimeSpan(18, 0, 0)
                };

                context.Klinikler.Add(klinik);
                await context.SaveChangesAsync();
            }

            string vetMail = "veteriner@sakarya.edu.tr";
            var vetHesap = await userManager.FindByEmailAsync(vetMail);
            if (vetHesap == null)
            {
                vetHesap = new ApplicationUser
                {
                    UserName = vetMail,
                    Email = vetMail,
                    AdSoyad = "Şahakan Gültekin",
                    EmailConfirmed = true
                };

                var sonuc = await userManager.CreateAsync(vetHesap, "sau");
                if (sonuc.Succeeded)
                    await userManager.AddToRoleAsync(vetHesap, "Veteriner");
            }

            if (!context.Veterinerler.Any() && vetHesap != null)
            {
                context.Veterinerler.Add(new Veteriner
                {
                    AdSoyad = "Şahakan Gültekin",
                    UzmanlikAlani = "Küçük Hayvan, Dahiliye",
                    Biyografi = "Küçük hayvan ve dahiliye uzmanı.",
                    KlinikId = klinik.Id,
                    UserId = vetHesap.Id
                });

                await context.SaveChangesAsync();
            }
        }
    }
}
