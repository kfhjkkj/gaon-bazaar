/** Opens Google Maps directions to a shop (no API key needed). */
export function openDirections(lat: number | null, lng: number | null, address: string | null) {
  const destination = lat !== null && lng !== null ? `${lat},${lng}` : encodeURIComponent(address ?? '');
  if (!destination) return;
  window.open(`https://www.google.com/maps/dir/?api=1&destination=${destination}`, '_blank');
}
