import { AfterViewInit, Component, ElementRef, Input, OnDestroy, ViewChild } from '@angular/core';
import * as L from 'leaflet';
import { Coordinates } from '../../core/geo';

@Component({
  selector: 'app-live-rider-map',
  standalone: true,
  template: '<div #mapHost class="map-host" role="img" aria-label="Map showing the rider and delivery location"></div>',
  styleUrl: './live-rider-map.component.scss',
})
export class LiveRiderMapComponent implements AfterViewInit, OnDestroy {
  @ViewChild('mapHost', { static: true }) private mapHost!: ElementRef<HTMLDivElement>;

  private map?: L.Map;
  private riderMarker?: L.Marker;
  private destinationMarker?: L.Marker;
  private connector?: L.Polyline;
  private rider: Coordinates | null = null;
  private destination: Coordinates | null = null;

  @Input()
  set riderPosition(value: Coordinates | null) {
    this.rider = value;
    this.renderMarkers();
  }

  @Input()
  set deliveryPosition(value: Coordinates | null) {
    this.destination = value;
    this.renderMarkers();
  }

  ngAfterViewInit() {
    this.map = L.map(this.mapHost.nativeElement, { zoomControl: true });
    L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
      maxZoom: 19,
      attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap contributors</a>',
    }).addTo(this.map);
    this.renderMarkers();
  }

  ngOnDestroy() {
    this.map?.remove();
  }

  private renderMarkers() {
    if (!this.map) return;

    const points: L.LatLngExpression[] = [];
    if (this.rider) {
      const location: L.LatLngExpression = [this.rider.latitude, this.rider.longitude];
      points.push(location);
      this.riderMarker = this.updateMarker(this.riderMarker, location, 'rider');
    } else {
      this.riderMarker?.remove();
      this.riderMarker = undefined;
    }

    if (this.destination) {
      const location: L.LatLngExpression = [this.destination.latitude, this.destination.longitude];
      points.push(location);
      this.destinationMarker = this.updateMarker(this.destinationMarker, location, 'delivery');
    } else {
      this.destinationMarker?.remove();
      this.destinationMarker = undefined;
    }

    if (points.length === 2) {
      if (this.connector) this.connector.setLatLngs(points);
      else this.connector = L.polyline(points, { color: '#7a1f2b', dashArray: '6 8', weight: 3 }).addTo(this.map);
      this.map.fitBounds(L.latLngBounds(points), { padding: [32, 32], maxZoom: 15 });
    } else {
      this.connector?.remove();
      this.connector = undefined;
      if (points.length === 1) this.map.setView(points[0], 14);
    }
  }

  private updateMarker(marker: L.Marker | undefined, point: L.LatLngExpression, kind: 'rider' | 'delivery') {
    if (marker) {
      marker.setLatLng(point);
      return marker;
    }
    return L.marker(point, {
      title: kind === 'rider' ? 'Rider location' : 'Delivery location',
      icon: L.divIcon({
        className: '',
        html: `<span class="gb-map-pin gb-map-pin--${kind}"></span>`,
        iconSize: [24, 24],
        iconAnchor: [12, 12],
      }),
    }).addTo(this.map!);
  }
}
