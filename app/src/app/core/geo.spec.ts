import { distanceBetweenCoordinatesKm } from './geo';

describe('distanceBetweenCoordinatesKm', () => {
  it('returns zero for the same coordinates', () => {
    expect(distanceBetweenCoordinatesKm({ latitude: 28.6, longitude: 77.2 }, { latitude: 28.6, longitude: 77.2 })).toBe(0);
  });

  it('calculates the straight-line distance between valid coordinates', () => {
    expect(distanceBetweenCoordinatesKm({ latitude: 0, longitude: 0 }, { latitude: 0, longitude: 1 })).toBeCloseTo(111.2, 1);
  });

  it('rejects invalid coordinates', () => {
    expect(distanceBetweenCoordinatesKm({ latitude: 91, longitude: 0 }, { latitude: 0, longitude: 0 })).toBeNull();
  });
});
