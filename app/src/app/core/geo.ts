export interface Coordinates {
  latitude: number;
  longitude: number;
}

export function distanceBetweenCoordinatesKm(from: Coordinates, to: Coordinates): number | null {
  const coordinates = [from.latitude, from.longitude, to.latitude, to.longitude];
  if (
    !coordinates.every(Number.isFinite) ||
    Math.abs(from.latitude) > 90 ||
    Math.abs(to.latitude) > 90 ||
    Math.abs(from.longitude) > 180 ||
    Math.abs(to.longitude) > 180
  ) {
    return null;
  }

  const radians = (degrees: number) => (degrees * Math.PI) / 180;
  const latitudeDelta = radians(to.latitude - from.latitude);
  const longitudeDelta = radians(to.longitude - from.longitude);
  const haversine =
    Math.sin(latitudeDelta / 2) ** 2 +
    Math.cos(radians(from.latitude)) * Math.cos(radians(to.latitude)) * Math.sin(longitudeDelta / 2) ** 2;
  return 6371 * 2 * Math.atan2(Math.sqrt(haversine), Math.sqrt(1 - haversine));
}
