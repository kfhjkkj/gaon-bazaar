using GaonBazaar.Api.Models;

namespace GaonBazaar.Api.Data;

public static class DemoDataSeeder
{
    public const int ShopOwnerId = 9001;
    public const int RiderId = 9002;
    public const int KiranaOwnerId = 9003;

    public static void Seed(AppDb db, IConfiguration configuration)
    {
        db.Database.EnsureCreated();
        if (db.Shops.Any()) return;

        var ownerPhone = configuration["Demo:ShopOwnerPhone"]
            ?? throw new InvalidOperationException("Demo:ShopOwnerPhone is required in demo mode.");
        var riderPhone = configuration["Demo:RiderPhone"]
            ?? throw new InvalidOperationException("Demo:RiderPhone is required in demo mode.");
        var kiranaOwnerPhone = configuration["Demo:KiranaOwnerPhone"]
            ?? throw new InvalidOperationException("Demo:KiranaOwnerPhone is required in demo mode.");

        db.Users.AddRange(
            new User { Id = ShopOwnerId, Phone = ownerPhone, Name = "Demo Restaurant Owner", Role = UserRole.ShopOwner },
            new User { Id = RiderId, Phone = riderPhone, Name = "Demo Delivery Rider", Role = UserRole.Rider },
            new User { Id = KiranaOwnerId, Phone = kiranaOwnerPhone, Name = "Demo Kirana Owner", Role = UserRole.ShopOwner });

        db.Shops.AddRange(
            new Shop
            {
                Id = 1,
                OwnerUserId = ShopOwnerId,
                Name = "Gaon Kitchen",
                Kind = ShopKind.Restaurant,
                Description = "Fresh meals and snacks made in the village.",
                AddressText = "Main Market Road",
                Latitude = 28.6139m,
                Longitude = 77.2090m,
                IsOpen = true,
                PrepMinutes = 20,
            },
            new Shop
            {
                Id = 2,
                OwnerUserId = KiranaOwnerId,
                Name = "Gaon Kirana",
                Kind = ShopKind.Grocery,
                Description = "Everyday groceries and essentials.",
                AddressText = "Near the bus stop",
                IsOpen = true,
                PrepMinutes = 10,
            },
            new Shop
            {
                Id = 3,
                Name = "Mithai Ghar",
                Kind = ShopKind.Sweets,
                Description = "Traditional sweets for every occasion.",
                AddressText = "Temple Street",
                IsOpen = false,
                PrepMinutes = 15,
            });

        const string milkPacks = "500,1000,2000";
        const string oilPacks = "500,1000,2000,5000";
        const string ricePacks = "1000,5000,10000,25000,50000";
        const string dalPacks = "500,1000,5000,25000,50000";
        const string flourPacks = "1000,5000,10000,25000,50000";

        static MenuItem GroceryItem(int id, string brand, string name, string category, decimal price, decimal mrp,
            string photo, string packSizes, PackUnit packUnit) => new()
        {
            Id = id,
            ShopId = 2,
            Brand = brand,
            Name = name,
            Category = category,
            Price = price,
            Mrp = mrp,
            PhotoUrl = photo,
            IsAvailable = true,
            PackUnit = packUnit,
            PackSizes = packSizes,
        };

        db.MenuItems.AddRange(
            new MenuItem { Id = 11, ShopId = 1, Name = "Aloo Paratha", Price = 60, Unit = "2 pieces", IsAvailable = true, IsVeg = true },
            new MenuItem { Id = 12, ShopId = 1, Name = "Veg Thali", Price = 140, Unit = "1 plate", IsAvailable = true, IsVeg = true },
            new MenuItem { Id = 13, ShopId = 1, Name = "Masala Chai", Price = 20, Unit = "1 cup", IsAvailable = true, IsVeg = true },

            GroceryItem(21, "Amul", "Taaza Toned Milk", "Milk & Dairy", 60, 66, "/assets/demo-groceries/fresh-milk.jpg", milkPacks, PackUnit.Volume),
            GroceryItem(22, "Amul", "Gold Full Cream Milk", "Milk & Dairy", 76, 82, "/assets/demo-groceries/fresh-milk.jpg", milkPacks, PackUnit.Volume),
            GroceryItem(23, "Mother Dairy", "Toned Milk", "Milk & Dairy", 60, 66, "/assets/demo-groceries/fresh-milk.jpg", milkPacks, PackUnit.Volume),
            GroceryItem(24, "Mother Dairy", "Full Cream Milk", "Milk & Dairy", 74, 80, "/assets/demo-groceries/fresh-milk.jpg", milkPacks, PackUnit.Volume),

            GroceryItem(25, "Bail Kolhu", "Kachi Ghani Mustard Oil", "Edible Oils", 185, 205, "/assets/demo-groceries/cooking-oil.jpg", oilPacks, PackUnit.Volume),
            GroceryItem(26, "Fortune", "Kachi Ghani Mustard Oil", "Edible Oils", 180, 198, "/assets/demo-groceries/cooking-oil.jpg", oilPacks, PackUnit.Volume),
            GroceryItem(27, "Patanjali", "Kachi Ghani Mustard Oil", "Edible Oils", 170, 190, "/assets/demo-groceries/cooking-oil.jpg", oilPacks, PackUnit.Volume),
            GroceryItem(28, "Fortune", "Sunflower Oil", "Edible Oils", 165, 182, "/assets/demo-groceries/sunflower-oil.jpg", oilPacks, PackUnit.Volume),
            GroceryItem(29, "Fortune", "Soyabean Oil", "Edible Oils", 150, 168, "/assets/demo-groceries/cooking-oil.jpg", oilPacks, PackUnit.Volume),
            GroceryItem(30, "Dhara", "Kachi Ghani Mustard Oil", "Edible Oils", 178, 195, "/assets/demo-groceries/cooking-oil.jpg", oilPacks, PackUnit.Volume),

            GroceryItem(31, "India Gate", "Classic Basmati Rice", "Rice & Basmati", 160, 185, "/assets/demo-groceries/basmati-rice.jpg", ricePacks, PackUnit.Weight),
            GroceryItem(32, "Daawat", "Rozana Basmati Rice", "Rice & Basmati", 95, 110, "/assets/demo-groceries/basmati-rice.jpg", ricePacks, PackUnit.Weight),
            GroceryItem(33, "Fortune", "Everyday Basmati Rice", "Rice & Basmati", 90, 105, "/assets/demo-groceries/basmati-rice.jpg", ricePacks, PackUnit.Weight),
            GroceryItem(34, "Kohinoor", "Charminar Basmati Rice", "Rice & Basmati", 125, 145, "/assets/demo-groceries/basmati-rice.jpg", ricePacks, PackUnit.Weight),
            GroceryItem(35, "Local Mill", "Sona Masoori Rice", "Rice & Basmati", 75, 88, "/assets/demo-groceries/basmati-rice.jpg", ricePacks, PackUnit.Weight),
            GroceryItem(36, "Local Mill", "Swarna Rice", "Rice & Basmati", 58, 68, "/assets/demo-groceries/basmati-rice.jpg", ricePacks, PackUnit.Weight),

            GroceryItem(37, "Tata Sampann", "Masoor Dal", "Dals & Pulses", 145, 162, "/assets/demo-groceries/pulses.jpg", dalPacks, PackUnit.Weight),
            GroceryItem(38, "Tata Sampann", "Urad Dal", "Dals & Pulses", 165, 184, "/assets/demo-groceries/pulses.jpg", dalPacks, PackUnit.Weight),
            GroceryItem(39, "Tata Sampann", "Toor Dal", "Dals & Pulses", 170, 190, "/assets/demo-groceries/pulses.jpg", dalPacks, PackUnit.Weight),
            GroceryItem(40, "Tata Sampann", "Moong Dal", "Dals & Pulses", 155, 174, "/assets/demo-groceries/pulses.jpg", dalPacks, PackUnit.Weight),
            GroceryItem(41, "Fortune", "Chana Dal", "Dals & Pulses", 105, 120, "/assets/demo-groceries/pulses.jpg", dalPacks, PackUnit.Weight),
            GroceryItem(42, "Local Mill", "Masoor Dal", "Dals & Pulses", 110, 125, "/assets/demo-groceries/pulses.jpg", dalPacks, PackUnit.Weight),
            GroceryItem(43, "Local Mill", "Urad Dal", "Dals & Pulses", 135, 152, "/assets/demo-groceries/pulses.jpg", dalPacks, PackUnit.Weight),

            GroceryItem(44, "Aashirvaad", "Shudh Chakki Atta", "Atta & Flour", 52, 58, "/assets/demo-groceries/wheat-flour.jpg", flourPacks, PackUnit.Weight),
            GroceryItem(45, "Fortune", "Chakki Fresh Atta", "Atta & Flour", 48, 54, "/assets/demo-groceries/wheat-flour.jpg", flourPacks, PackUnit.Weight),
            GroceryItem(46, "Pillsbury", "Chakki Fresh Atta", "Atta & Flour", 55, 62, "/assets/demo-groceries/wheat-flour.jpg", flourPacks, PackUnit.Weight),
            GroceryItem(47, "Local Chakki", "Whole Wheat Atta", "Atta & Flour", 42, 48, "/assets/demo-groceries/wheat-flour.jpg", flourPacks, PackUnit.Weight),

            new MenuItem
            {
                Id = 101, ShopId = 3, Name = "Jalebi", Price = 240, Unit = "per kg", IsAvailable = true, IsVeg = true,
                PackUnit = PackUnit.Weight, PackSizes = "250,500,1000",
            },
            new MenuItem { Id = 102, ShopId = 3, Name = "Gulab Jamun", Price = 30, Unit = "2 pieces", IsAvailable = true, IsVeg = true });

        db.PlatformSettings.Add(new PlatformSettings
        {
            Id = 1,
            UpiEnabled = true,
            MerchantVpa = "gaonbazaar@upi",
            MerchantName = "Gaon Bazaar",
            PlatformFee = 5m,
            BagFee = 5m,
            FoodCommissionPct = 10m
        });

        db.SaveChanges();
    }
}
