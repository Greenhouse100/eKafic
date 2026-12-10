import 'package:flutter/material.dart';
import 'package:flutter_map/flutter_map.dart';
import 'package:latlong2/latlong.dart';

/// Odabir lokacije klikom na kartu (OpenStreetMap). Vraća odabrane koordinate.
class MapPickerDialog extends StatefulWidget {
  const MapPickerDialog({super.key, this.pocetna});

  final LatLng? pocetna;

  @override
  State<MapPickerDialog> createState() => _MapPickerDialogState();
}

class _MapPickerDialogState extends State<MapPickerDialog> {
  static const _sarajevo = LatLng(43.8563, 18.4131);
  LatLng? _odabrano;

  @override
  void initState() {
    super.initState();
    _odabrano = widget.pocetna;
  }

  @override
  Widget build(BuildContext context) {
    return Dialog(
      child: SizedBox(
        width: 760,
        height: 560,
        child: Column(children: [
          ListTile(
            title: const Text('Odaberite lokaciju kafića'),
            subtitle: Text(_odabrano == null
                ? 'Kliknite na kartu da postavite lokaciju.'
                : 'Odabrano: ${_odabrano!.latitude.toStringAsFixed(5)}, ${_odabrano!.longitude.toStringAsFixed(5)}'),
            trailing: IconButton(tooltip: 'Zatvori', icon: const Icon(Icons.close), onPressed: () => Navigator.pop(context)),
          ),
          Expanded(
            child: FlutterMap(
              options: MapOptions(
                initialCenter: widget.pocetna ?? _sarajevo,
                initialZoom: widget.pocetna == null ? 12 : 15,
                onTap: (_, point) => setState(() => _odabrano = point),
              ),
              children: [
                TileLayer(
                  urlTemplate: 'https://tile.openstreetmap.org/{z}/{x}/{y}.png',
                  userAgentPackageName: 'ba.ekafic.desktop',
                ),
                if (_odabrano != null)
                  MarkerLayer(markers: [
                    Marker(
                      point: _odabrano!,
                      width: 40,
                      height: 40,
                      alignment: Alignment.topCenter,
                      child: Icon(Icons.location_on, size: 40, color: Theme.of(context).colorScheme.error),
                    ),
                  ]),
              ],
            ),
          ),
          Padding(
            padding: const EdgeInsets.all(12),
            child: Row(mainAxisAlignment: MainAxisAlignment.end, children: [
              TextButton(onPressed: () => Navigator.pop(context), child: const Text('Odustani')),
              const SizedBox(width: 8),
              FilledButton(
                onPressed: _odabrano == null ? null : () => Navigator.pop(context, _odabrano),
                child: const Text('Potvrdi lokaciju'),
              ),
            ]),
          ),
        ]),
      ),
    );
  }
}
