using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Bioop.Data
{
    public class BioopContext : IdentityDbContext<ApplicationUser>
    {
        public BioopContext()
        {
        }

        public BioopContext(DbContextOptions<BioopContext> options)
            : base(options)
        {
        }

        public DbSet<Address> Address { get; set; }
        public DbSet<AdminTheme> AdminTheme { get; set; }
        public DbSet<ApplicationUser> ApplicationUsers { get; set; }
        public DbSet<Blog> Blog { get; set; }
        public DbSet<BlogTag> BlogTag { get; set; }
        public DbSet<Config> Config { get; set; }
        public DbSet<City> City { get; set; }
        public DbSet<ContactUs> ContactUs { get; set; }
        public DbSet<MainMenu> MainMenu { get; set; }
        public DbSet<MainSlider> MainSlider { get; set; }
        public DbSet<Order> Order { get; set; }
        public DbSet<OrderDetail> OrderDetail { get; set; }
        public DbSet<PaymentPortal> PaymentPortal { get; set; }
        public DbSet<Product> Product { get; set; }
        public DbSet<ProductColor> ProductColor { get; set; }
        public DbSet<ProductGallery> ProductGallery { get; set; }
        public DbSet<ProductPageBackground> ProductPageBackground { get; set; }
        public DbSet<ProductSize> ProductSize { get; set; }
        public DbSet<ProductTag> ProductTag { get; set; }
        public DbSet<Size> Size { get; set; }
        public DbSet<State> State { get; set; }
        public DbSet<ShortLink> ShortLink { get; set; }
        public DbSet<SpecialOfferQueue> SpecialOfferQueue { get; set; }
        public DbSet<SpecialOfferQueueDetail> SpecialOfferQueueDetail { get; set; }
        public DbSet<Tag> Tag { get; set; }
        public DbSet<UploadedFiles> UploadedFiles { get; set; }
        public DbSet<Wishlist> Wishlist { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.HasDefaultSchema("dbo");
        }

        protected override void OnConfiguring(DbContextOptionsBuilder builder)
        {
            if (!builder.IsConfigured)
            {
                IConfigurationRoot configuration = new ConfigurationBuilder().SetBasePath(System.IO.Directory.GetCurrentDirectory()).AddJsonFile("appsettings.json").Build();
                builder.UseSqlServer(configuration.GetConnectionString("DefaultConnection"));
            }

            base.OnConfiguring(builder);
        }
    }
}
