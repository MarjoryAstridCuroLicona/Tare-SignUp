using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;

namespace UESAN.Ecommerce.Client;

public class Program
{
    public static async Task<int> Main(string[] args)
    {
        var baseUrl = args.Length > 0 ? args[0] : "http://localhost:5000"; // override with API url if needed
        using var http = new HttpClient { BaseAddress = new Uri(baseUrl) };

        Console.WriteLine("=== Registrar usuario (signup) ===");
        var user = new UserCreateDTO();

        Console.Write("First name: ");
        user.FirstName = Console.ReadLine();

        Console.Write("Last name: ");
        user.LastName = Console.ReadLine();

        Console.Write("Date of birth (yyyy-MM-dd) or leave empty: ");
        var dob = Console.ReadLine();
        if (!string.IsNullOrWhiteSpace(dob) && DateTime.TryParse(dob, out var dt))
        {
            user.DateOfBirth = DateOnly.FromDateTime(dt);
        }

        Console.Write("Country: ");
        user.Country = Console.ReadLine();

        Console.Write("Address: ");
        user.Address = Console.ReadLine();

        Console.Write("Email: ");
        user.Email = Console.ReadLine();

        Console.Write("Password: ");
        user.Password = ReadPassword();

        Console.Write("Type (A=Admin, U=User) default U: ");
        var type = Console.ReadLine();
        user.Type = string.IsNullOrWhiteSpace(type) ? "U" : type;

        try
        {
            var response = await http.PostAsJsonAsync("/api/user/signup", user);
            if (response.IsSuccessStatusCode)
            {
                var created = await response.Content.ReadFromJsonAsync<CreatedResponse>();
                Console.WriteLine($"Usuario creado con Id: {created?.Id}");
                return 0;
            }

            var text = await response.Content.ReadAsStringAsync();
            Console.WriteLine($"Error: {(int)response.StatusCode} - {response.ReasonPhrase}\n{text}");
            return 1;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Exception: {ex.Message}");
            return 2;
        }
    }

    private static string ReadPassword()
    {
        var pwd = string.Empty;
        ConsoleKey key;
        do
        {
            var keyInfo = Console.ReadKey(intercept: true);
            key = keyInfo.Key;
            if (key == ConsoleKey.Backspace && pwd.Length > 0)
            {
                pwd = pwd[0..^1];
                Console.Write("\b \b");
            }
            else if (!char.IsControl(keyInfo.KeyChar))
            {
                pwd += keyInfo.KeyChar;
                Console.Write("*");
            }
        } while (key != ConsoleKey.Enter);
        Console.WriteLine();
        return pwd;
    }

    private class CreatedResponse { public int Id { get; set; } }
}
