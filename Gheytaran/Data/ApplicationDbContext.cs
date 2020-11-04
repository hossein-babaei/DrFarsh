using Helpers;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Gheytaran.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext()
        {
        }

        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Address> Address { get; set; }
        public DbSet<AdminTheme> AdminTheme { get; set; }
        public DbSet<ApplicationUser> ApplicationUser { get; set; }
        public DbSet<Attr> Attr { get; set; }
        public DbSet<AttrValue> AttrValue { get; set; }
        public DbSet<Blog> Blog { get; set; }
        public DbSet<BlogTag> BlogTag { get; set; }
        public DbSet<Brand> Brand { get; set; }
        public DbSet<Category> Category { get; set; }
        public DbSet<City> City { get; set; }
        public DbSet<Comment> Comment { get; set; }
        public DbSet<Complaint> Complaint { get; set; }
        public DbSet<Config> Config { get; set; }
        public DbSet<ContactUs> ContactUs { get; set; }
        public DbSet<MainSlider> MainSlider { get; set; }
        public DbSet<Order> Order { get; set; }
        public DbSet<OrderDetail> OrderDetail { get; set; }
        public DbSet<PaymentPortal> PaymentPortal { get; set; }
        public DbSet<Product> Product { get; set; }
        public DbSet<ProductAttr> ProductAttr { get; set; }
        public DbSet<ProductGallery> ProductGallery { get; set; }
        public DbSet<ProductRelated> ProductRelated { get; set; }
        public DbSet<ProductTag> ProductTag { get; set; }
        public DbSet<ProductVariants> ProductVariant { get; set; }
        public DbSet<PromotionCode> PromotionCode { get; set; }
        public DbSet<ShortLink> ShortLink { get; set; }
        public DbSet<Size> Size { get; set; }
        public DbSet<State> State { get; set; }
        public DbSet<Tag> Tag { get; set; }
        public DbSet<UploadedFile> UploadedFiles { get; set; }
        public DbSet<UsersFeedbackSlider> UsersFeedbackSlider { get; set; }
        public DbSet<Wishlist> Wishlist { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.HasDefaultSchema("dbo");

            //modelBuilder.Entity<Product>().HasQueryFilter(a => !string.IsNullOrEmpty(a.Picture) && a.ProductAttrs.Count > 0 && a.ProductVariants.Count > 0);

            modelBuilder.Entity<ProductAttr>().HasOne(i => i.Product).WithMany(a => a.ProductAttrs).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<ProductAttr>().HasOne(i => i.AttrValue).WithMany(a => a.ProductAttrs).OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<Config>().HasData(new Config { Id = 1, OrderNumber = 10000, ShippingPrice = 25000, FreeShippingLimit = 500000, HomeActiveSliderCategoryId = 1 });
        }

        protected override void OnConfiguring(DbContextOptionsBuilder builder)
        {
            if (!builder.IsConfigured)
            {
                builder.UseSqlServer(ConfigurationManager.AppSetting["ConnectionStrings:DefaultConnection"]);
            }

            base.OnConfiguring(builder);
        }
    }
}
