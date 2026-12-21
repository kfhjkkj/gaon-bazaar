# Gaon Bazaar (गाँव बाज़ार)

Village food and grocery ordering app.
Stack: Ionic + Angular 22 + Capacitor (Android), .NET 10 API, SQL Server (Azure SQL), SCSS.
Build requirements: Node.js 24.15 or newer and the .NET 10 SDK.

## Folders

- `app/`  Ionic Angular app (Hindi first). Pages: login (OTP), shops, menu, checkout, order tracking, my orders, shop owner panel.
- `api/GaonBazaar.Api/`  .NET API: OTP + JWT login, shops, menu, orders with status rules, SignalR live updates.
- `sql/schema.sql`  SQL Server tables.
- `.github/workflows/`  Cloud builds (test APK for the app, build check for the API).
- `docs/CODE_GUIDE.md`  Developer guide: structure, rules, how to add screens, texts and languages.

## What works in this first version (Phase 1)

- Hindi and English (switch on the login, home and shop screens, choice is remembered)
- Login with mobile number + OTP
- Shop list, open/closed, menus with sold-out items
- Restaurant owners can update menu prices, photos and stock; customers see the latest price
- Checkout refreshes stale prices/stock, blocks out-of-stock items, and records the purchased price and photo on the invoice
- Cart and cash orders for pickup or delivery
- ₹5 platform fee on every order (shown separately in the bill)
- Customer order tracking and order history, with live OpenStreetMap rider location and an approximate straight-line distance
- Restaurant owner panel: view orders, accept or reject, update preparation status, open/closed switch
- Rider panel: view ready deliveries, accept a delivery, mark picked up and delivered
- Order status rules and live updates for customer, restaurant and rider
- Server checks prices, stock, shop open, and who is allowed to change an order

## Not built yet

- Razorpay UPI payment (switch is off in `app/src/environments/environment.ts`)
- Real SMS for OTP (the development OTP is written only to the API terminal; it is never returned by the API)
- Azure Blob, Google Places and Firebase features need their respective credentials configured
- Refresh tokens (login lasts 7 days)

## Setup order

1. **Database:** create an Azure SQL database and run `sql/schema.sql`. For an existing database,
   run `sql/migrations/001_add_platform_fee.sql` through
   `sql/migrations/006_menu_item_brand_category.sql` in order.
   Create your admin login: `INSERT INTO Users (Phone, Name, Role) VALUES ('[YOUR PHONE]', 'Admin', 4);`
2. **API:** production startup remains disabled until a real SMS provider replaces the development
   console sender. Then deploy `api/GaonBazaar.Api` to an Azure App Service and configure
   `ConnectionStrings__Default`, a randomly generated secret in `Jwt__Key` (at least 32 bytes), and
   `Cors__Origins__0` with the exact HTTPS origin of the production web app. Never use the
   development JWT key in production.
3. **App:** put your API address in `app/src/environments/environment.ts` (`apiBase`).
4. **Test APK:** push this folder to GitHub. The "Android app build" action makes a test APK
   (Actions tab > latest run > Artifacts). Install it on your phone.
5. **Add a shop:** log in as admin, then call `POST /api/admin/shops` (use the Swagger page in development)
   with the owner's phone, shop name and kind. The owner logs in with that phone and sees the shop panel.

## Local end-to-end testing without SQL

Run the API and app in separate terminals:

```powershell
# Terminal 1
cd api\GaonBazaar.Api
dotnet run --launch-profile http

# Terminal 2
cd app
npm start
```

Open `http://localhost:8100`. The development app points to the API at `http://localhost:5181`.
The Development API uses a seeded in-memory database (`Demo:UseInMemoryDatabase` in
`api/GaonBazaar.Api/appsettings.Development.json`) for OTPs, demo accounts, sample shops and menus,
and orders. The API generates an in-memory signing key on startup. Request an OTP from the app and
enter the code printed in the API terminal (it is not sent back to the browser). Restarting the API
invalidates existing login tokens along with resetting demo data.

Test accounts:

- Customer: `9876543210` (or any valid number other than the owner/rider numbers)
- Gaon Kitchen owner: `9999999991`
- Gaon Kirana owner: `9999999993`
- Rider: `9999999992`

Sign in as the customer and place an order. Use the matching shop owner account to see and process
it: `9999999991` for Gaon Kitchen or `9999999993` for Gaon Kirana. Sign in as the rider to accept a
ready delivery and mark it picked up and delivered. Return to the customer account to see the final
order status. The profile address is saved in browser storage by phone number and prefilled at
delivery checkout; it is local to that browser until address persistence is added to the API/database.
Demo data resets whenever the API restarts, and demo mode is blocked outside Development. The seeded
demo accounts do not include an Admin user.

The Android launch screen uses Gaon Bazaar saffron branding. After the saved customer session loads,
the app briefly welcomes the customer by name. Rider locations are shared while the rider is online;
the displayed distance is a straight-line estimate, not a road-route distance.

Grocery sale prices are entered as `Price` per kg or litre for pack products; optional `MRP` must be
higher. The app calculates the rounded discount automatically and offers 250 g/ml through 50 kg/L
pack sizes, including bulk rice sacks. The hardcoded Gaon Kirana demo catalog contains sample brands
and illustrative prices for milk, edible oil, rice, dals and atta. The prices and stock-photo
thumbnails are not exact live SKU listings or brand endorsements. Replace the sample prices and
photos with merchant-verified product data and photos before production. Merchant photo uploads use
Azure Blob Storage and require `AzureBlob:ConnectionString`.

The demo photos are locally stored copies and are used under the Pexels license (free use;
attribution is optional). Photographer credits and source pages:

- Fresh milk shelves: Nothing Ahead, [Pexels](https://www.pexels.com/photo/shelves-with-various-milk-boxes-7451957/)
- Rice at a market: Justin Brinkhoff, [Pexels](https://www.pexels.com/photo/white-rice-grains-on-white-sack-5167396/)
- Wheat flour: Klaus Nielsen, [Pexels](https://www.pexels.com/photo/craft-bag-with-flour-and-shovel-6294375/)
- Sunflower oil: Kader D. Kahraman, [Pexels](https://www.pexels.com/photo/golden-olive-and-sunflower-oils-in-glass-bottles-31275834/)
- Cooking oil: RDNE Stock project, [Pexels](https://www.pexels.com/photo/crop-unrecognizable-chef-pouring-oil-in-frying-pan-4910221/)
- Assorted grains and pulses: Kumaran Sonof Vijayan, [Pexels](https://www.pexels.com/photo/assorted-grains-on-red-ceramic-bowls-6086066/)

## Before the Play Store

- Real SMS provider for OTP, Razorpay, privacy policy page, signed release build (AAB).
- Keep secrets (keystore, JWT key, database password) out of GitHub.
