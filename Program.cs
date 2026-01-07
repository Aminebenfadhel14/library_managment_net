using LibraryManagementSystem.Data;
using LibraryManagementSystem.Models;
using LibraryManagementSystem.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Routing;
using System.Linq;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<LibraryContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"),
        sqlOptions => sqlOptions.EnableRetryOnFailure()));

builder.Services.AddIdentity<ApplicationUser, IdentityRole>()
    .AddEntityFrameworkStores<LibraryContext>()
    .AddDefaultTokenProviders()
    .AddDefaultUI(); // ensure Identity Razor pages (Login/Register) are available

// Ensure redirects and cookie paths point to the Identity UI area
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Identity/Account/Login";
    options.LogoutPath = "/Identity/Account/Logout";
    options.AccessDeniedPath = "/Identity/Account/AccessDenied";
});

builder.Services.AddScoped<IBookRepository, BookRepository>();
builder.Services.AddScoped<IAuthorRepository, AuthorRepository>();
builder.Services.AddScoped<ILoanRepository, LoanRepository>();
builder.Services.AddScoped<IReservationRepository, ReservationRepository>();

builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();

var app = builder.Build();

// Ensure DB exists and migrations are applied (development convenience) and seed roles/admin
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<LibraryContext>();

        // Apply migrations instead of deleting database
        try
        {
            // Check if database exists, if not create it
            if (!context.Database.CanConnect())
            {
                context.Database.EnsureCreated();
            }
            else
            {
                // Apply migrations to update schema without losing data
                context.Database.Migrate();
            }
        }
        catch
        {
            // If migrations fail, try to ensure database exists
            try
            {
                context.Database.EnsureCreated();
            }
            catch
            {
                // If all fails, log but don't crash
                var logger = services.GetService<ILogger<Program>>();
                logger?.LogWarning("Could not initialize database. Please check connection string.");
            }
        }

        // Ensure missing columns are present for existing databases (safe ALTERs)
        try
        {
            var sql = @"
IF COL_LENGTH('Authors','Country') IS NULL
    ALTER TABLE Authors ADD Country NVARCHAR(50) NULL;
IF COL_LENGTH('Books','Genre') IS NULL
    ALTER TABLE Books ADD Genre NVARCHAR(50) NULL;
IF COL_LENGTH('Books','Language') IS NULL
    ALTER TABLE Books ADD Language NVARCHAR(50) NULL;
IF COL_LENGTH('Loans','DueDate') IS NULL
    ALTER TABLE Loans ADD DueDate DATETIME2 NOT NULL DEFAULT DATEADD(day, 14, GETDATE());
IF COL_LENGTH('Loans','ReservationId') IS NULL
    ALTER TABLE Loans ADD ReservationId INT NULL;
IF COL_LENGTH('Loans','Amount') IS NULL
    ALTER TABLE Loans ADD Amount DECIMAL(10,2) NOT NULL DEFAULT 5.00;
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Reservations')
BEGIN
    CREATE TABLE Reservations (
        Id INT PRIMARY KEY IDENTITY(1,1),
        BookId INT NOT NULL,
        UserId NVARCHAR(450) NOT NULL,
        ReservationDate DATETIME2 NOT NULL DEFAULT GETDATE(),
        ExpirationDate DATETIME2 NULL,
        Status INT NOT NULL DEFAULT 0,
        QueuePosition INT NOT NULL DEFAULT 1,
        NotificationSentDate DATETIME2 NULL,
        FOREIGN KEY (BookId) REFERENCES Books(Id) ON DELETE CASCADE,
        FOREIGN KEY (UserId) REFERENCES AspNetUsers(Id) ON DELETE CASCADE
    );
    CREATE INDEX IX_Reservations_BookId ON Reservations(BookId);
    CREATE INDEX IX_Reservations_UserId ON Reservations(UserId);
END
";
            context.Database.ExecuteSqlRaw(sql);
        }
        catch { /* ignore if raw SQL fails */ }

        // Seed roles and admin user
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

        var adminRole = "Admin";
        var userRole = "User";

        if (!roleManager.RoleExistsAsync(adminRole).GetAwaiter().GetResult())
        {
            roleManager.CreateAsync(new IdentityRole(adminRole)).GetAwaiter().GetResult();
        }

        if (!roleManager.RoleExistsAsync(userRole).GetAwaiter().GetResult())
        {
            roleManager.CreateAsync(new IdentityRole(userRole)).GetAwaiter().GetResult();
        }

        var adminEmail = "admin@local.dev";
        var admin = userManager.FindByEmailAsync(adminEmail).GetAwaiter().GetResult();
        if (admin == null)
        {
            admin = new ApplicationUser { UserName = adminEmail, Email = adminEmail, EmailConfirmed = true };
            userManager.CreateAsync(admin, "Admin123!").GetAwaiter().GetResult();
            userManager.AddToRoleAsync(admin, adminRole).GetAwaiter().GetResult();
        }

        // Seed sample authors and books for development if none exist
        if (!context.Authors.Any())
        {
            var authors = new[]
            {
                new Author { FullName = "Jane Austen", Country = "England" },
                new Author { FullName = "Victor Hugo", Country = "France" },
                new Author { FullName = "J.R.R. Tolkien", Country = "England" },
                new Author { FullName = "Isaac Asimov", Country = "USA" },
                new Author { FullName = "George Orwell", Country = "England" },
                new Author { FullName = "C.S. Lewis", Country = "Northern Ireland" },
                new Author { FullName = "Stephen King", Country = "USA" },
                new Author { FullName = "Agatha Christie", Country = "England" }
            };
            context.Authors.AddRange(authors);
            context.SaveChanges();

            var books = new[]
            {
                // Jane Austen - Romantic/Literature
                new Book { Title = "Pride and Prejudice", AuthorId = 1, Genre = "Romantic", Language = "English", IsAvailable = true },
                new Book { Title = "Emma", AuthorId = 1, Genre = "Romantic", Language = "English", IsAvailable = true },
                
                // Victor Hugo - Literature/Action
                new Book { Title = "Les Mis�rables", AuthorId = 2, Genre = "Literature", Language = "French", IsAvailable = true },
                new Book { Title = "The Hunchback of Notre-Dame", AuthorId = 2, Genre = "Literature", Language = "French", IsAvailable = true },
                
                // J.R.R. Tolkien - Fantasy
                new Book { Title = "The Lord of the Rings", AuthorId = 3, Genre = "Fantasy", Language = "English", IsAvailable = true },
                new Book { Title = "The Hobbit", AuthorId = 3, Genre = "Fantasy", Language = "English", IsAvailable = true },
                
                // Isaac Asimov - Sci-Fi/Science
                new Book { Title = "Foundation", AuthorId = 4, Genre = "Sci-Fi", Language = "English", IsAvailable = true },
                new Book { Title = "I, Robot", AuthorId = 4, Genre = "Sci-Fi", Language = "English", IsAvailable = true },
                
                // George Orwell - Literature
                new Book { Title = "1984", AuthorId = 5, Genre = "Literature", Language = "English", IsAvailable = true },
                new Book { Title = "Animal Farm", AuthorId = 5, Genre = "Literature", Language = "English", IsAvailable = true },
                
                // C.S. Lewis - Fantasy/Religious
                new Book { Title = "The Chronicles of Narnia", AuthorId = 6, Genre = "Fantasy", Language = "English", IsAvailable = true },
                new Book { Title = "The Screwtape Letters", AuthorId = 6, Genre = "Religious", Language = "English", IsAvailable = true },
                
                // Stephen King - Action/Fantasy
                new Book { Title = "The Shining", AuthorId = 7, Genre = "Action", Language = "English", IsAvailable = true },
                new Book { Title = "It", AuthorId = 7, Genre = "Fantasy", Language = "English", IsAvailable = true },
                
                // Agatha Christie - Action/Literature
                new Book { Title = "Murder on the Orient Express", AuthorId = 8, Genre = "Action", Language = "English", IsAvailable = true },
                new Book { Title = "And Then There Were None", AuthorId = 8, Genre = "Action", Language = "English", IsAvailable = true }
            };
            context.Books.AddRange(books);
            context.SaveChanges();
        }
    }
    catch (Exception ex)
    {
        var logger = services.GetService<ILogger<Program>>();
        logger?.LogError(ex, "An error occurred while initializing the database and seeding roles.");
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

// IMPORTANT: Map Razor Pages first so Pages/Index.cshtml handles root "/" requests
app.MapRazorPages();

// Then map controller routes (so controller default route no longer captures "/")
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Books}/{action=Index}/{id?}");

// Diagnostic endpoint: lists registered endpoints (plain text)
app.MapGet("/_endpoints", (EndpointDataSource ds) =>
{
    var lines = ds.Endpoints
        .Select(e =>
        {
            var route = (e as RouteEndpoint)?.RoutePattern?.RawText ?? "";
            return $"{(e.DisplayName ?? "(no name)")}  {route}";
        });
    return Results.Text(string.Join("\n", lines), "text/plain");
}).AllowAnonymous();

app.Run();
