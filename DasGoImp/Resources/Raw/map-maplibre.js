window.initMapLibreEngine = (onReady, onFail) => {
  let settled = false;
  const fail = (reason) => {
    if (settled) return;
    settled = true;
    try { if (map) map.remove(); } catch {}
    document.getElementById('map').innerHTML = '';
    onFail(reason);
  };

  let map = null;
  const timer = setTimeout(() => fail('MapLibre timed out loading vector tiles.'), 6500);

  window.__dasgoLoadCss([
    'https://cdn.jsdelivr.net/npm/maplibre-gl@5.2.0/dist/maplibre-gl.css',
    'https://unpkg.com/maplibre-gl@5.2.0/dist/maplibre-gl.css'
  ]);

  window.__dasgoLoadScriptChain([
    'https://cdn.jsdelivr.net/npm/maplibre-gl@5.2.0/dist/maplibre-gl.js',
    'https://unpkg.com/maplibre-gl@5.2.0/dist/maplibre-gl.js'
  ], () => window.maplibregl, () => {
    try {
      const ml = window.maplibregl;
      map = new ml.Map({
        container: 'map',
        style: 'https://tiles.openfreemap.org/styles/liberty',
        center: [120.94, 14.33],
        zoom: 14,
        maxZoom: 19,
        dragRotate: false,
        pitchWithRotate: false,
        cooperativeGestures: false,
        attributionControl: true
      });

      let destinationMarker = null;
      let startMarker = null;
      let userLocationMarker = null;
      let transitStopMarkers = [];
      let lastRouteBounds = null;
      let currentBottomPadding = 240;

      const getSafeBottomPadding = () => {
        const canvasHeight = map && map.getContainer ? map.getContainer().clientHeight : 600;
        const maxSafe = Math.max(24, canvasHeight - 160);
        return Math.max(24, Math.min(Math.round(currentBottomPadding), maxSafe));
      };

      const fitRouteToViewport = (duration = 550) => {
        if (!lastRouteBounds) return;
        map.fitBounds(lastRouteBounds, {
          padding: { top: 48, right: 36, bottom: getSafeBottomPadding(), left: 36 },
          maxZoom: 16,
          duration
        });
      };

      const clearTransitGraphics = () => {
        for (const m of transitStopMarkers) m.remove();
        transitStopMarkers = [];
        for (const id of ['dasgo-route-lines', 'dasgo-route-casing', 'dasgo-walk-lines', 'dasgo-walk-casing']) {
          if (map.getLayer(id)) map.removeLayer(id);
        }
        for (const id of ['dasgo-route-src', 'dasgo-walk-src']) {
          if (map.getSource(id)) map.removeSource(id);
        }
      };

      map.on('click', (event) => {
        const pt = { latitude: event.lngLat.lat, longitude: event.lngLat.lng };
        if (destinationMarker) destinationMarker.remove();
        destinationMarker = new ml.Marker({ color: '#e94356' }).setLngLat([pt.longitude, pt.latitude]).addTo(map);
        window.selectedDestination = pt;
      });

      map.on('error', (e) => {
        if (!settled) fail((e && e.error && e.error.message) || 'MapLibre rendering error.');
      });

      map.on('load', () => {
        if (settled) return;
        settled = true;
        clearTimeout(timer);
        map.resize();

        const api = {
          center: (lat, lon, zoom = 16) => {
            window.selectedDestination = { latitude: lat, longitude: lon };
            if (destinationMarker) destinationMarker.remove();
            destinationMarker = new ml.Marker({ color: '#e94356' }).setLngLat([lon, lat]).addTo(map);
            map.flyTo({ center: [lon, lat], zoom });
          },
          location: (lat, lon) => {
            window.userLocation = { latitude: lat, longitude: lon };
            if (userLocationMarker) userLocationMarker.remove();
            const el = document.createElement('div');
            el.className = 'user-gps-dot';
            userLocationMarker = new ml.Marker({ element: el })
              .setLngLat([lon, lat])
              .setPopup(new ml.Popup({ offset: 14 }).setText('Your Current Location'))
              .addTo(map);
            map.flyTo({
              center: [lon, lat],
              zoom: 16,
              padding: { top: 48, right: 36, bottom: getSafeBottomPadding(), left: 36 },
              duration: 600
            });
          },
          route: (sLat, sLon, dLat, dLon) => {
            if (startMarker) startMarker.remove();
            const el = document.createElement('div');
            el.className = 'location-dot';
            startMarker = new ml.Marker({ element: el }).setLngLat([sLon, sLat]).addTo(map);
            if (destinationMarker) destinationMarker.remove();
            destinationMarker = new ml.Marker({ color: '#d92b2b' }).setLngLat([dLon, dLat]).addTo(map);
            map.flyTo({ center: [dLon, dLat + 0.015], zoom: 13.5 });
          },
          transit: (payload) => {
            if (!payload || !payload.start || !payload.dest) return;
            clearTransitGraphics();

            if (startMarker) startMarker.remove();
            const startEl = document.createElement('div');
            startEl.className = 'location-dot';
            startMarker = new ml.Marker({ element: startEl })
              .setLngLat([payload.start.lon, payload.start.lat])
              .setPopup(new ml.Popup({ offset: 14 }).setText(payload.start.name || 'Start'))
              .addTo(map);

            if (destinationMarker) destinationMarker.remove();
            destinationMarker = new ml.Marker({ color: '#d92b2b' })
              .setLngLat([payload.dest.lon, payload.dest.lat])
              .setPopup(new ml.Popup({ offset: 18 }).setText(payload.dest.name || 'Destination'))
              .addTo(map);

            const bounds = new ml.LngLatBounds();
            bounds.extend([payload.start.lon, payload.start.lat]);
            bounds.extend([payload.dest.lon, payload.dest.lat]);

            const transitFeatures = [];
            const walkFeatures = [];
            for (const leg of (payload.legs || [])) {
              if (!leg.coordinates || leg.coordinates.length < 2) continue;
              for (const c of leg.coordinates) bounds.extend(c);
              const feat = {
                type: 'Feature',
                properties: { color: leg.color || '#F6A000', name: leg.name || '' },
                geometry: { type: 'LineString', coordinates: leg.coordinates }
              };
              if (leg.isWalk) walkFeatures.push(feat);
              else transitFeatures.push(feat);
            }

            if (walkFeatures.length > 0) {
              map.addSource('dasgo-walk-src', { type: 'geojson', data: { type: 'FeatureCollection', features: walkFeatures } });
              map.addLayer({ id: 'dasgo-walk-casing', type: 'line', source: 'dasgo-walk-src', layout: { 'line-cap': 'round', 'line-join': 'round' }, paint: { 'line-color': '#ffffff', 'line-width': 6 } });
              map.addLayer({ id: 'dasgo-walk-lines', type: 'line', source: 'dasgo-walk-src', layout: { 'line-cap': 'round', 'line-join': 'round' }, paint: { 'line-color': '#2A75D3', 'line-width': 4, 'line-dasharray': [1.5, 2] } });
            }

            if (transitFeatures.length > 0) {
              map.addSource('dasgo-route-src', { type: 'geojson', data: { type: 'FeatureCollection', features: transitFeatures } });
              map.addLayer({ id: 'dasgo-route-casing', type: 'line', source: 'dasgo-route-src', layout: { 'line-cap': 'round', 'line-join': 'round' }, paint: { 'line-color': '#ffffff', 'line-width': 8 } });
              map.addLayer({ id: 'dasgo-route-lines', type: 'line', source: 'dasgo-route-src', layout: { 'line-cap': 'round', 'line-join': 'round' }, paint: { 'line-color': ['get', 'color'], 'line-width': 5 } });
            }

            for (const stop of (payload.stops || [])) {
              if (stop.kind !== 'board' && stop.kind !== 'alight') continue;
              const dot = document.createElement('div');
              dot.className = 'stop-dot-major';
              if (stop.color) dot.style.borderColor = stop.color;
              const marker = new ml.Marker({ element: dot }).setLngLat([stop.lon, stop.lat]);
              if (stop.name) marker.setPopup(new ml.Popup({ offset: 10 }).setText((stop.kind === 'board' ? 'Board: ' : 'Alight: ') + stop.name));
              marker.addTo(map);
              transitStopMarkers.push(marker);
            }

            lastRouteBounds = bounds;
            fitRouteToViewport(600);
          },
          setBottomPadding: (bottomPx, shouldRefit = true) => {
            if (typeof bottomPx === 'number' && !Number.isNaN(bottomPx)) {
              currentBottomPadding = bottomPx;
            }
            if (shouldRefit && lastRouteBounds) {
              fitRouteToViewport(320);
            }
          },
          refitRoute: () => {
            fitRouteToViewport(450);
          }
        };

        onReady(api);
      });
    } catch (err) {
      clearTimeout(timer);
      fail((err && err.message) || 'WebGL initialization failed.');
    }
  }, (err) => {
    clearTimeout(timer);
    fail(err || 'Failed to load MapLibre script.');
  });
};
