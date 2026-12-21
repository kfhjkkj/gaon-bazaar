// Set apiBase to your deployed API address, for example https://gaonbazaar-api.azurewebsites.net
// For testing on the Android emulator against a local API use http://10.0.2.2:5000
export const environment = {
  // Your village name, shown at the top of the home screen.
  villageName: '[GAON KA NAAM]',
  apiBase: 'https://[YOUR-API].azurewebsites.net',
  platformFee: 5,
  // Switch features on or off here. UPI needs Razorpay to be set up first.
  // Delivery fee. Must match "Delivery" in the API's appsettings.json. Items worth freeAbove or more get free delivery.
  delivery: { fee: 20, freeAbove: 99 },
  features: {
    delivery: true,
    upi: true,
  },
};
