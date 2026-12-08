window.initLeafletEngine = (onReady, onFail) => {
  let settled = false;
  let map = null;
  const fail = (reason) => {
    if (settled) return;
    settled = true;
    try { if (map) map.remove(); } catch {}
    document.getElementById('map').innerHTML = '';
    onFail(reason);
  };

  window.__dasgoLoadCss([
    'https://cdn.jsdelivr.net/npm/leaflet@1.9.4/dist/leaflet.css',
    'https://unpkg.com/leaflet@1.9.4/dist/leaflet.css'
  ]);

  window.__dasgoLoadScriptChain([
    'https://cdn.jsdelivr.net/npm/leaflet@1.9.4/dist/leaflet.js',
    'https://unpkg.com/leaflet@1.9.4/dist/leaflet.js'
  ], () => window.L, () => {
    try {
      const L = window.L;
      map = L.map('map', { zoomControl: false, attributionControl: true }).setView([14.33, 120.94], 14);
      L.control.attribution({ prefix: false }).addTo(map);

      let tileLoads = 0;
      let tileErrors = 0;
      let swappedToOsm = false;
      const tileProviders = [
        'https://basemaps.cartocdn.com/rastertiles/voyager/{z}/{x}/{y}.png',
        'https://tile.openstreetmap.org/{z}/{x}/{y}.png'
      ];

      let activeLayer = null;
      const attachTileLayer = (url) => {
        if (activeLayer) map.removeLayer(activeLayer);
        activeLayer = L.tileLayer(url, { maxZoom: 19, attribution: '© OpenStreetMap' });
        activeLayer.on('tileload', () => {
          tileLoads++;
          markReady();
        });
        activeLayer.on('tileerror', () => {
          tileErrors++;
          if (tileLoads === 0 && !swappedToOsm && tileErrors >= 3) {
            swappedToOsm = true;
            tileErrors = 0;
            attachTileLayer(tileProviders[1]);
          } else if (tileLoads === 0 && swappedToOsm && tileErrors >= 4) {
            fail('Map tiles could not load. Check emulator internet or DNS.');
          }
        });
        activeLayer.addTo(map);
      };

      let destinationMarker = null;
      let startMarker = null;
      let userLocationMarker = null;
      let lastRouteBounds = null;
      let currentBottomPadding = 240;
      const routeLayerGroup = L.layerGroup().addTo(map);

      const getSafeBottomPadding = () => {
        const containerHeight = map && map.getSize ? map.getSize().y : 600;
        const maxSafe = Math.max(24, containerHeight - 160);
        return Math.max(24, Math.min(Math.round(currentBottomPadding), maxSafe));
      };

      const fitRouteToViewport = () => {
        if (!lastRouteBounds) return;
        map.fitBounds(lastRouteBounds, {
          paddingTopLeft: [36, 48],
          paddingBottomRight: [36, getSafeBottomPadding()],
          maxZoom: 16
        });
      };

      const pinIcon = (color) => L.divIcon({
        className: '',
        html: `<div style="width:20px;height:20px;border-radius:50% 50% 50% 0;transform:rotate(-45deg);background:${color};border:2.5px solid #fff;box-shadow:0 1px 5px #0006;"></div>`,
        iconSize: [20, 20],
        iconAnchor: [10, 20]
      });

      const dotIcon = () => L.divIcon({
        className: '',
        html: '<div class="location-dot"></div>',
        iconSize: [18, 18],
        iconAnchor: [9, 9]
      });

      const gpsDotIcon = () => L.divIcon({
        className: '',
        html: '<div class="user-gps-dot"></div>',
        iconSize: [18, 18],
        iconAnchor: [9, 9]
      });

      const stopIcon = (color) => L.divIcon({
        className: '',
        html: `<div class="stop-dot-major" style="border-color:${color || '#111'}"></div>`,
        iconSize: [13, 13],
        iconAnchor: [6, 6]
      });

      map.on('click', (e) => {
        const pt = { latitude: e.latlng.lat, longitude: e.latlng.lng };
        if (destinationMarker) map.removeLayer(destinationMarker);
        destinationMarker = L.marker([pt.latitude, pt.longitude], { icon: pinIcon('#e94356') }).addTo(map);
        window.selectedDestination = pt;
      });

      const api = {
        center: (lat, lon, zoom = 16) => {
          window.selectedDestination = { latitude: lat, longitude: lon };
          if (destinationMarker) map.removeLayer(destinationMarker);
          destinationMarker = L.marker([lat, lon], { icon: pinIcon('#e94356') }).addTo(map);
          map.setView([lat, lon], zoom);
        },
        location: (lat, lon) => {
          window.userLocation = { latitude: lat, longitude: lon };
          if (userLocationMarker) map.removeLayer(userLocationMarker);
          userLocationMarker = L.marker([lat, lon], { icon: gpsDotIcon() })
            .bindPopup('Your Current Location')
            .addTo(map);
          map.setView([lat, lon], 16);
          const pad = getSafeBottomPadding();
          if (pad > 60) {
            map.panBy([0, Math.round(pad / 2)], { animate: true });
          }
        },
        route: (sLat, sLon, dLat, dLon) => {
          if (startMarker) map.removeLayer(startMarker);
          startMarker = L.marker([sLat, sLon], { icon: dotIcon() }).addTo(map);
          if (destinationMarker) map.removeLayer(destinationMarker);
          destinationMarker = L.marker([dLat, dLon], { icon: pinIcon('#d92b2b') }).addTo(map);
          map.setView([dLat + 0.015, dLon], 13.5);
        },
        transit: (payload) => {
          if (!payload || !payload.start || !payload.dest) return;
          routeLayerGroup.clearLayers();

          if (startMarker) map.removeLayer(startMarker);
          startMarker = L.marker([payload.start.lat, payload.start.lon], { icon: dotIcon() })
            .bindPopup(payload.start.name || 'Start')
            .addTo(map);

          if (destinationMarker) map.removeLayer(destinationMarker);
          destinationMarker = L.marker([payload.dest.lat, payload.dest.lon], { icon: pinIcon('#d92b2b') })
            .bindPopup(payload.dest.name || 'Destination')
            .addTo(map);

          const bounds = L.latLngBounds([[payload.start.lat, payload.start.lon], [payload.dest.lat, payload.dest.lon]]);
          for (const leg of (payload.legs || [])) {
            if (!leg.coordinates || leg.coordinates.length < 2) continue;
            const latLngs = leg.coordinates.map((c) => [c[1], c[0]]);
            for (const pt of latLngs) bounds.extend(pt);

            if (leg.isWalk) {
              L.polyline(latLngs, { color: '#ffffff', weight: 6, opacity: 0.95 }).addTo(routeLayerGroup);
              L.polyline(latLngs, { color: '#2A75D3', weight: 4, dashArray: '6 8' }).addTo(routeLayerGroup);
            } else {
              L.polyline(latLngs, { color: '#ffffff', weight: 8, opacity: 0.95 }).addTo(routeLayerGroup);
              L.polyline(latLngs, { color: leg.color || '#F6A000', weight: 5, opacity: 0.95 }).addTo(routeLayerGroup);
            }
          }

          for (const stop of (payload.stops || [])) {
            if (stop.kind !== 'board' && stop.kind !== 'alight') continue;
            const marker = L.marker([stop.lat, stop.lon], { icon: stopIcon(stop.color) });
            if (stop.name) marker.bindPopup((stop.kind === 'board' ? 'Board: ' : 'Alight: ') + stop.name);
            marker.addTo(routeLayerGroup);
          }

          lastRouteBounds = bounds;
          fitRouteToViewport();
        },
        setBottomPadding: (bottomPx, shouldRefit = true) => {
          if (typeof bottomPx === 'number' && !Number.isNaN(bottomPx)) {
            currentBottomPadding = bottomPx;
          }
          if (shouldRefit && lastRouteBounds) {
            fitRouteToViewport();
          }
        },
        refitRoute: () => {
          fitRouteToViewport();
        }
      };

      const markReady = () => {
        if (settled) return;
        settled = true;
        map.invalidateSize();
        onReady(api);
      };

      attachTileLayer(tileProviders[0]);
      setTimeout(() => { if (!settled && tileLoads > 0) markReady(); }, 100);
      setTimeout(() => { if (!settled && tileErrors === 0) markReady(); }, 2500);
    } catch (err) {
      fail((err && err.message) || 'Leaflet initialization failed.');
    }
  }, (err) => fail(err || 'Failed to load Leaflet map script.'));
};
