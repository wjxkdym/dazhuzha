"""Audit real menu meshes and the pixel/local-unit regression without launching Unity."""
import argparse
import hashlib
import json
import math
from pathlib import Path
import re
import struct
import sys
import warnings


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--game', type=Path, required=True)
    parser.add_argument('--manifest', type=Path, required=True)
    parser.add_argument('--output', type=Path, required=True)
    parser.add_argument('--unitypy-path', type=Path)
    parser.add_argument('--unity-version', required=True, help='Actual UnityPlayer ProductVersion, without the revision hash')
    parser.add_argument('--failure-log', type=Path)
    parser.add_argument('--control-log', type=Path)
    args = parser.parse_args()
    if args.unitypy_path:
        sys.path.insert(0, str(args.unitypy_path))
    import UnityPy
    from UnityPy.helpers.MeshHelper import MeshHandler
    warnings.filterwarnings('ignore')
    UnityPy.config.FALLBACK_UNITY_VERSION = args.unity_version
    layers = json.loads(args.manifest.read_text('utf-8-sig'))['layers']
    names = {layer['name'] for layer in layers}
    bundle = args.game / 'TheBazaar_Data/StreamingAssets/aa/StandaloneWindows64/scenes_heroselect_scenes_all.bundle'
    env = UnityPy.load(str(bundle))
    sprites = {}
    for obj in env.objects:
        if obj.type.name == 'Sprite':
            sprite = obj.read()
            if sprite.m_Name in names:
                assert sprite.m_Name not in sprites, 'Duplicate original sprite: ' + sprite.m_Name
                sprites[sprite.m_Name] = (sprite, obj.version)
    assert set(sprites) == names, 'Current client is missing menu sprites'
    results = []
    for layer in layers:
        sprite, version = sprites[layer['name']]
        mesh = MeshHandler(sprite.m_RD, version)
        mesh.process()
        positions = mesh.m_Vertices
        triangles = [list(t) for group in mesh.get_triangles() for t in group]
        assert len(positions) == len(layer['vertices']) == layer['vertexCount']
        assert max(abs(a-b) for actual, expected in zip(positions, layer['vertices'])
                   for a, b in zip(actual, expected)) <= 0.0001
        assert triangles == layer['triangles']
        assert all(0 <= i < len(positions) for t in triangles for i in t)
        assert len(sprite.m_Bones) == layer['bones']
        assert len(sprite.m_RD.m_Bindpose) == layer['bindposes']
        assert sprite.m_RD.texture.deref_parse_as_object().m_Name == layer['textureName']
        assert len(layer['uv']) == len(positions)
        assert all(math.isfinite(n) for uv in layer['uv'] for n in uv)
        image = args.manifest.parent / 'art' / layer['file']
        image_bytes = image.read_bytes()
        assert hashlib.sha256(image_bytes).hexdigest() == layer['sha256'].lower()
        assert image_bytes[:8] == b'\x89PNG\r\n\x1a\n'
        width, height = struct.unpack('>II', image_bytes[16:24])
        # This is the documented OverrideGeometry input contract, not a Unity runtime emulation.
        invalid = [i for i, (x, y, *_) in enumerate(positions)
                   if x < 0 or y < 0 or x > width or y > height]
        assert invalid, 'Regression fixture must exercise the old invalid input'
        results.append(dict(name=layer['name'], vertices=len(positions), triangles=len(triangles),
                            bones=len(sprite.m_Bones), pngSize=[width, height],
                            oldOverrideInvalidVertices=len(invalid), currentClientMeshMatches=True,
                            pngSha256=layer['sha256']))
    report = dict(scope='Offline current-client asset audit and documented API precondition check; no Unity execution',
                  unityVersion=args.unity_version, passedLayers=len(results), skinnedLayers=sum(r['bones'] > 0 for r in results),
                  oldOverrideInvalidLayers=sum(r['oldOverrideInvalidVertices'] > 0 for r in results),
                  bundleSha256=hashlib.sha256(bundle.read_bytes()).hexdigest(), layers=results)
    if args.failure_log:
        failure = args.failure_log.read_text('utf-8-sig', errors='replace')
        pairs = re.findall(r'Invalid vertex array\. Some vertices are outside of the Sprite rectangle: '
                           r'\(([\d.]+), ([\d.]+)\)\.\s*\n\[Info\s*:\s*大猪扎 · 主界面\] Prepared ([^:]+):', failure)
        logged = {name: [int(float(w)), int(float(h))] for w, h, name in pairs}
        matched = [r['name'] for r in results if logged.get(r['name']) == r['pngSize']]
        report['failureLog'] = dict(nativeErrorLines=len(re.findall(r'^Invalid vertex array\.', failure, re.M)),
                                    errorsFollowedByPrepared=len(pairs), dimensionsMatchPngLayers=matched)
    if args.control_log:
        control = args.control_log.read_text('utf-8-sig', errors='replace')
        report['disabledModuleControl'] = dict(vertexErrorCount=control.count('Invalid vertex array'),
                                               limitation='Single ablation run; not a candidate repair or full replay compatibility test')
    args.output.parent.mkdir(parents=True, exist_ok=True)
    args.output.write_text(json.dumps(report, ensure_ascii=False, indent=2), 'utf-8')
    print(json.dumps({k: v for k, v in report.items() if k != 'layers'}, ensure_ascii=False))


if __name__ == '__main__':
    main()
