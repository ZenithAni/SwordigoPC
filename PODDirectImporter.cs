#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;

namespace SwordigoTools
{
    [ScriptedImporter(1, "pod")]
    public sealed class PODDirectImporter : ScriptedImporter
    {
        [SerializeField] float importScale = 0.01f;
        [SerializeField] bool mirrorZ = true;
        [SerializeField] bool flipTextureV;
        [SerializeField] bool generateMeshColliders;

        public override void OnImportAsset(AssetImportContext context)
        {
            try
            {
                PodScene scene = PodParser.Parse(File.ReadAllBytes(context.assetPath));
                string modelName = Path.GetFileNameWithoutExtension(context.assetPath);
                GameObject root = new GameObject(modelName);

                Material[] materials = BuildMaterials(scene, context);
                Mesh[] meshes = BuildMeshes(scene, context);
                BuildHierarchy(scene, root, meshes, materials);

                if (scene.nodes.Count == 0)
                {
                    for (int i = 0; i < meshes.Length; i++)
                    {
                        GameObject child = new GameObject("Mesh_" + i);
                        child.transform.SetParent(root.transform, false);
                        child.AddComponent<MeshFilter>().sharedMesh = meshes[i];
                        MeshRenderer renderer = child.AddComponent<MeshRenderer>();
                        renderer.sharedMaterial = materials.Length > 0 ? materials[0] : null;
                        if (generateMeshColliders)
                            child.AddComponent<MeshCollider>().sharedMesh = meshes[i];
                    }
                }

                context.AddObjectToAsset("POD_Root", root);
                context.SetMainObject(root);
            }
            catch (Exception exception)
            {
                context.LogImportError("POD import failed: " + exception);
                GameObject failed = new GameObject(Path.GetFileNameWithoutExtension(context.assetPath) + "_IMPORT_FAILED");
                context.AddObjectToAsset("Failed", failed);
                context.SetMainObject(failed);
            }
        }

        Mesh[] BuildMeshes(PodScene scene, AssetImportContext context)
        {
            Mesh[] result = new Mesh[scene.meshes.Count];
            for (int meshIndex = 0; meshIndex < scene.meshes.Count; meshIndex++)
            {
                PodMesh source = scene.meshes[meshIndex];
                Mesh mesh = new Mesh
                {
                    name = Path.GetFileNameWithoutExtension(context.assetPath) + "_Mesh_" + meshIndex,
                    indexFormat = source.vertexCount > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16
                };

                Vector3[] vertices = new Vector3[source.vertexCount];
                bool hasUnpack = source.unpackMatrix != null && source.unpackMatrix.Length == 16;
                Matrix4x4 unpack = hasUnpack ? ToMatrix(source.unpackMatrix) : Matrix4x4.identity;
                for (int i = 0; i < vertices.Length; i++)
                {
                    Vector3 value = new Vector3(
                        source.positions[i * 3],
                        source.positions[i * 3 + 1],
                        source.positions[i * 3 + 2]);
                    if (hasUnpack) value = unpack.MultiplyPoint3x4(value);
                    if (mirrorZ) value.z = -value.z;
                    vertices[i] = value * importScale;
                }
                mesh.vertices = vertices;

                if (source.normals != null && source.normals.Length >= source.vertexCount * 3)
                {
                    Vector3[] normals = new Vector3[source.vertexCount];
                    for (int i = 0; i < normals.Length; i++)
                    {
                        Vector3 value = new Vector3(
                            source.normals[i * 3],
                            source.normals[i * 3 + 1],
                            source.normals[i * 3 + 2]);
                        if (hasUnpack) value = unpack.MultiplyVector(value);
                        if (mirrorZ) value.z = -value.z;
                        normals[i] = value.normalized;
                    }
                    mesh.normals = normals;
                }

                if (source.uv0 != null && source.uv0.Length >= source.vertexCount * 2)
                {
                    Vector2[] uv = new Vector2[source.vertexCount];
                    for (int i = 0; i < uv.Length; i++)
                    {
                        float v = source.uv0[i * 2 + 1];
                        uv[i] = new Vector2(source.uv0[i * 2], flipTextureV ? 1f - v : v);
                    }
                    mesh.uv = uv;
                }

                int[] triangles = (int[])source.indices.Clone();
                if (mirrorZ)
                {
                    for (int i = 0; i + 2 < triangles.Length; i += 3)
                    {
                        int swap = triangles[i + 1];
                        triangles[i + 1] = triangles[i + 2];
                        triangles[i + 2] = swap;
                    }
                }
                mesh.triangles = triangles;

                if (mesh.normals == null || mesh.normals.Length != source.vertexCount)
                    mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                if (mesh.uv != null && mesh.uv.Length == source.vertexCount)
                {
                    try { mesh.RecalculateTangents(); }
                    catch { }
                }

                result[meshIndex] = mesh;
                context.AddObjectToAsset("Mesh_" + meshIndex, mesh);
            }
            return result;
        }

        Material[] BuildMaterials(PodScene scene, AssetImportContext context)
        {
            int count = Mathf.Max(1, scene.materials.Count);
            Material[] result = new Material[count];
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            for (int i = 0; i < count; i++)
            {
                PodMaterial source = i < scene.materials.Count ? scene.materials[i] : new PodMaterial();
                Material material = new Material(shader)
                {
                    name = string.IsNullOrWhiteSpace(source.name) ? "POD_Material_" + i : source.name
                };

                Color color = new Color(source.diffuse.x, source.diffuse.y, source.diffuse.z, source.opacity);
                if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
                if (material.HasProperty("_Color")) material.SetColor("_Color", color);
                if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.15f);

                Texture2D texture = FindTexture(scene, source.diffuseTextureIndex, context.assetPath);
                if (texture != null)
                {
                    if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
                    if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", texture);
                }
                else if (source.diffuseTextureIndex >= 0 && source.diffuseTextureIndex < scene.textures.Count)
                {
                    context.LogImportWarning("Texture not found: " + scene.textures[source.diffuseTextureIndex]);
                }

                if (source.opacity < 0.999f)
                {
                    material.SetOverrideTag("RenderType", "Transparent");
                    if (material.HasProperty("_Surface")) material.SetFloat("_Surface", 1f);
                    if (material.HasProperty("_SrcBlend")) material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                    if (material.HasProperty("_DstBlend")) material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                    if (material.HasProperty("_ZWrite")) material.SetFloat("_ZWrite", 0f);
                    material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    material.renderQueue = 3000;
                }

                result[i] = material;
                context.AddObjectToAsset("Material_" + i, material);
            }
            return result;
        }

        static Texture2D FindTexture(PodScene scene, int index, string podAssetPath)
        {
            if (index < 0 || index >= scene.textures.Count) return null;
            string fileName = scene.textures[index].Replace('\\', '/');
            string directory = Path.GetDirectoryName(podAssetPath).Replace('\\', '/');
            string directPath = (directory + "/" + fileName).Replace("//", "/");
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(directPath);
            if (texture != null) return texture;

            string searchName = Path.GetFileNameWithoutExtension(fileName);
            string[] matches = AssetDatabase.FindAssets(searchName + " t:Texture2D");
            foreach (string guid in matches)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (string.Equals(Path.GetFileName(path), Path.GetFileName(fileName), StringComparison.OrdinalIgnoreCase))
                    return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
            return null;
        }

        void BuildHierarchy(PodScene scene, GameObject root, Mesh[] meshes, Material[] materials)
        {
            if (scene.nodes.Count == 0) return;
            GameObject[] objects = new GameObject[scene.nodes.Count];

            for (int i = 0; i < objects.Length; i++)
            {
                PodNode node = scene.nodes[i];
                objects[i] = new GameObject(string.IsNullOrWhiteSpace(node.name) ? "Node_" + i : node.name);
            }

            for (int i = 0; i < objects.Length; i++)
            {
                PodNode node = scene.nodes[i];
                Transform parent = node.parentIndex >= 0 && node.parentIndex < objects.Length
                    ? objects[node.parentIndex].transform
                    : root.transform;
                objects[i].transform.SetParent(parent, false);
                ApplyNodeTransform(objects[i].transform, node);

                if (node.objectIndex >= 0 && node.objectIndex < meshes.Length)
                {
                    objects[i].AddComponent<MeshFilter>().sharedMesh = meshes[node.objectIndex];
                    MeshRenderer renderer = objects[i].AddComponent<MeshRenderer>();
                    int materialIndex = node.materialIndex >= 0 && node.materialIndex < materials.Length
                        ? node.materialIndex : 0;
                    renderer.sharedMaterial = materials.Length > 0 ? materials[materialIndex] : null;
                    if (generateMeshColliders)
                        objects[i].AddComponent<MeshCollider>().sharedMesh = meshes[node.objectIndex];
                }
            }
        }

        void ApplyNodeTransform(Transform target, PodNode node)
        {
            if (node.position != null && node.position.Length >= 3)
            {
                Vector3 position = new Vector3(node.position[0], node.position[1], node.position[2]);
                if (mirrorZ) position.z = -position.z;
                target.localPosition = position * importScale;
            }

            if (node.rotation != null && node.rotation.Length >= 4)
            {
                Quaternion rotation = new Quaternion(
                    node.rotation[0], node.rotation[1], node.rotation[2], node.rotation[3]);
                if (mirrorZ) rotation = new Quaternion(-rotation.x, -rotation.y, rotation.z, rotation.w);
                target.localRotation = rotation;
            }

            if (node.scale != null && node.scale.Length >= 3)
                target.localScale = new Vector3(node.scale[0], node.scale[1], node.scale[2]);
        }

        static Matrix4x4 ToMatrix(float[] value)
        {
            Matrix4x4 matrix = new Matrix4x4();
            for (int column = 0; column < 4; column++)
                for (int row = 0; row < 4; row++)
                    matrix[row, column] = value[column * 4 + row];
            return matrix;
        }
    }

    static class PodParser
    {
        const uint EndMask = 0x80000000u;

        public static PodScene Parse(byte[] bytes)
        {
            Reader reader = new Reader(bytes);
            PodScene scene = new PodScene();
            string version = null;

            while (reader.TryHeader(out uint tag, out int length))
            {
                int end = reader.Position + length;
                if (tag == 1000) version = ReadString(reader, length);
                else if (tag == 1001) ParseScene(reader, scene);
                else reader.Position = end;
                if (reader.Position < end) reader.Position = end;
            }

            if (version != "AB.POD.2.0")
                throw new InvalidDataException("Expected AB.POD.2.0, got " + (version ?? "<missing>"));
            return scene;
        }

        static void ParseScene(Reader reader, PodScene scene)
        {
            uint endTag = 1001u | EndMask;
            while (reader.TryHeader(out uint tag, out int length))
            {
                if (tag == endTag) { reader.Skip(length); return; }
                int end = reader.Position + length;
                switch (tag)
                {
                    case 2006: scene.meshNodeCount = ReadInt(reader, length); break;
                    case 2009: scene.frameCount = ReadInt(reader, length); break;
                    case 2012: scene.meshes.Add(ParseMesh(reader)); break;
                    case 2013: scene.nodes.Add(ParseNode(reader)); break;
                    case 2014: scene.textures.Add(ParseTexture(reader)); break;
                    case 2015: scene.materials.Add(ParseMaterial(reader)); break;
                    default: reader.Position = end; break;
                }
                if (reader.Position < end) reader.Position = end;
            }
        }

        static PodMesh ParseMesh(Reader reader)
        {
            RawMesh raw = new RawMesh();
            uint endTag = 2012u | EndMask;
            while (reader.TryHeader(out uint tag, out int length))
            {
                if (tag == endTag) { reader.Skip(length); break; }
                int end = reader.Position + length;
                switch (tag)
                {
                    case 6000: raw.vertexCount = ReadInt(reader, length); break;
                    case 6001: raw.faceCount = ReadInt(reader, length); break;
                    case 6003: raw.faces = ParseElement(reader, 6003); break;
                    case 6006: raw.positions = ParseElement(reader, 6006); break;
                    case 6007: raw.normals = ParseElement(reader, 6007); break;
                    case 6010:
                        if (raw.uv0 == null) raw.uv0 = ParseElement(reader, 6010);
                        else SkipContainer(reader, 6010);
                        break;
                    case 6014: raw.interleaved = reader.ReadBytes(length); break;
                    case 6020: raw.unpackMatrix = ReadFloats(reader, length); break;
                    case 6021: raw.primitiveType = ReadInt(reader, length); break;
                    default: reader.Position = end; break;
                }
                if (reader.Position < end) reader.Position = end;
            }

            PodMesh mesh = new PodMesh
            {
                vertexCount = raw.vertexCount,
                faceCount = raw.faceCount,
                primitiveType = raw.primitiveType,
                positions = Unpack(raw.interleaved, raw.positions, raw.vertexCount, 3),
                normals = Unpack(raw.interleaved, raw.normals, raw.vertexCount, 3),
                uv0 = Unpack(raw.interleaved, raw.uv0, raw.vertexCount, 2),
                indices = Indices(raw.faces, raw.faceCount, raw.primitiveType == 1 ? 4 : 3),
                unpackMatrix = raw.unpackMatrix
            };
            if (mesh.positions.Length < mesh.vertexCount * 3)
                throw new InvalidDataException("POD mesh has no usable vertex data.");
            return mesh;
        }

        static PodNode ParseNode(Reader reader)
        {
            PodNode node = new PodNode();
            uint endTag = 2013u | EndMask;
            while (reader.TryHeader(out uint tag, out int length))
            {
                if (tag == endTag) { reader.Skip(length); return node; }
                int end = reader.Position + length;
                switch (tag)
                {
                    case 5000: node.objectIndex = ReadSigned(reader, length); break;
                    case 5001: node.name = ReadString(reader, length); break;
                    case 5002: node.materialIndex = ReadSigned(reader, length); break;
                    case 5003: node.parentIndex = ReadSigned(reader, length); break;
                    case 5004: node.position = ReadFloats(reader, length); break;
                    case 5005: node.rotation = ReadFloats(reader, length); break;
                    case 5006: node.scale = ReadFloats(reader, length); break;
                    case 5007:
                        if (node.position == null || node.position.Length == 0)
                            node.position = First(ReadFloats(reader, length), 3);
                        else reader.Position = end;
                        break;
                    case 5008:
                        if (node.rotation == null || node.rotation.Length == 0)
                            node.rotation = First(ReadFloats(reader, length), 4);
                        else reader.Position = end;
                        break;
                    case 5009:
                        if (node.scale == null || node.scale.Length == 0)
                            node.scale = First(ReadFloats(reader, length), 3);
                        else reader.Position = end;
                        break;
                    default: reader.Position = end; break;
                }
                if (reader.Position < end) reader.Position = end;
            }
            return node;
        }

        static PodMaterial ParseMaterial(Reader reader)
        {
            PodMaterial material = new PodMaterial();
            uint endTag = 2015u | EndMask;
            while (reader.TryHeader(out uint tag, out int length))
            {
                if (tag == endTag) { reader.Skip(length); return material; }
                int end = reader.Position + length;
                switch (tag)
                {
                    case 3000: material.name = ReadString(reader, length); break;
                    case 3001: material.diffuseTextureIndex = ReadSigned(reader, length); break;
                    case 3002: material.opacity = length >= 4 ? reader.ReadSingle() : 1f; break;
                    case 3004:
                        float[] values = ReadFloats(reader, length);
                        if (values.Length >= 3) material.diffuse = new Vector3(values[0], values[1], values[2]);
                        break;
                    default: reader.Position = end; break;
                }
                if (reader.Position < end) reader.Position = end;
            }
            return material;
        }

        static string ParseTexture(Reader reader)
        {
            string fileName = "";
            uint endTag = 2014u | EndMask;
            while (reader.TryHeader(out uint tag, out int length))
            {
                if (tag == endTag) { reader.Skip(length); return fileName; }
                int end = reader.Position + length;
                if (tag == 4000) fileName = ReadString(reader, length);
                else reader.Position = end;
                if (reader.Position < end) reader.Position = end;
            }
            return fileName;
        }

        static DataElement ParseElement(Reader reader, uint block)
        {
            DataElement element = new DataElement();
            uint endTag = block | EndMask;
            while (reader.TryHeader(out uint tag, out int length))
            {
                if (tag == endTag) { reader.Skip(length); return element; }
                int end = reader.Position + length;
                switch (tag)
                {
                    case 9000: element.type = length >= 4 ? reader.ReadUInt32() : 0; break;
                    case 9001: element.components = ReadInt(reader, length); break;
                    case 9002: element.stride = ReadInt(reader, length); break;
                    case 9003: element.data = reader.ReadBytes(length); break;
                    default: reader.Position = end; break;
                }
                if (reader.Position < end) reader.Position = end;
            }
            return element;
        }

        static void SkipContainer(Reader reader, uint block)
        {
            uint endTag = block | EndMask;
            while (reader.TryHeader(out uint tag, out int length))
            {
                reader.Skip(length);
                if (tag == endTag) return;
            }
        }

        static float[] Unpack(byte[] interleaved, DataElement element, int count, int wanted)
        {
            if (element == null || element.data == null || count <= 0) return Array.Empty<float>();
            int size = ComponentSize(element.type);
            int components = element.components > 0 ? element.components : wanted;
            int readComponents = Mathf.Min(components, wanted);
            int stride = element.stride > 0 ? element.stride : components * size;
            byte[] source;
            int baseOffset;

            if (interleaved != null && interleaved.Length > 0)
            {
                if (element.data.Length < 4) return Array.Empty<float>();
                source = interleaved;
                baseOffset = (int)BitConverter.ToUInt32(element.data, 0);
            }
            else
            {
                source = element.data;
                baseOffset = 0;
            }

            float[] values = new float[count * wanted];
            for (int vertex = 0; vertex < count; vertex++)
            {
                int start = baseOffset + vertex * stride;
                for (int component = 0; component < readComponents; component++)
                {
                    int offset = start + component * size;
                    if (offset < 0 || offset + size > source.Length) return values;
                    values[vertex * wanted + component] = Scalar(element.type, source, offset);
                }
            }
            return values;
        }

        static int[] Indices(DataElement element, int faceCount, int verticesPerFace)
        {
            if (element == null || element.data == null) return Array.Empty<int>();
            int size = ComponentSize(element.type);
            int count = faceCount * verticesPerFace;
            List<int> raw = new List<int>(count);
            for (int i = 0; i < count; i++)
            {
                int offset = i * size;
                if (offset + size > element.data.Length) break;
                raw.Add(Index(element.type, element.data, offset));
            }
            if (verticesPerFace != 4) return raw.ToArray();

            List<int> triangles = new List<int>(faceCount * 6);
            for (int i = 0; i + 3 < raw.Count; i += 4)
            {
                triangles.Add(raw[i]); triangles.Add(raw[i + 1]); triangles.Add(raw[i + 2]);
                triangles.Add(raw[i]); triangles.Add(raw[i + 2]); triangles.Add(raw[i + 3]);
            }
            return triangles.ToArray();
        }

        static int ComponentSize(uint type)
        {
            if (type == 3 || type == 11 || type == 12 || type == 16) return 2;
            if (type == 10 || type == 13 || type == 14 || type == 15) return 1;
            return 4;
        }

        static float Scalar(uint type, byte[] data, int offset)
        {
            switch (type)
            {
                case 1: return BitConverter.ToSingle(data, offset);
                case 2: return BitConverter.ToInt32(data, offset);
                case 3: return BitConverter.ToUInt16(data, offset);
                case 10: return data[offset];
                case 11: return BitConverter.ToInt16(data, offset);
                case 12: return Mathf.Max(-1f, BitConverter.ToInt16(data, offset) / 32767f);
                case 13: return (sbyte)data[offset];
                case 14: return Mathf.Max(-1f, (sbyte)data[offset] / 127f);
                case 15: return data[offset] / 255f;
                case 16: return BitConverter.ToUInt16(data, offset) / 65535f;
                case 17: return BitConverter.ToUInt32(data, offset);
                default: return 0f;
            }
        }

        static int Index(uint type, byte[] data, int offset)
        {
            int size = ComponentSize(type);
            if (size == 1) return data[offset];
            if (size == 2) return BitConverter.ToUInt16(data, offset);
            return unchecked((int)BitConverter.ToUInt32(data, offset));
        }

        static int ReadInt(Reader reader, int length) => length >= 4 ? unchecked((int)reader.ReadUInt32()) : 0;
        static int ReadSigned(Reader reader, int length) => length >= 4 ? reader.ReadInt32() : -1;

        static float[] ReadFloats(Reader reader, int length)
        {
            int count = length / 4;
            float[] values = new float[count];
            for (int i = 0; i < count; i++) values[i] = reader.ReadSingle();
            if (length > count * 4) reader.Skip(length - count * 4);
            return values;
        }

        static float[] First(float[] values, int count)
        {
            if (values == null || values.Length == 0) return Array.Empty<float>();
            float[] result = new float[Mathf.Min(values.Length, count)];
            Array.Copy(values, result, result.Length);
            return result;
        }

        static string ReadString(Reader reader, int length)
        {
            byte[] bytes = reader.ReadBytes(length);
            int zero = Array.IndexOf(bytes, (byte)0);
            if (zero < 0) zero = bytes.Length;
            return System.Text.Encoding.UTF8.GetString(bytes, 0, zero);
        }

        static Matrix4x4 ToMatrix(float[] value)
        {
            Matrix4x4 matrix = new Matrix4x4();
            for (int column = 0; column < 4; column++)
                for (int row = 0; row < 4; row++)
                    matrix[row, column] = value[column * 4 + row];
            return matrix;
        }

        sealed class Reader
        {
            readonly byte[] data;
            public int Position { get; set; }
            public int Remaining => data.Length - Position;

            public Reader(byte[] data) { this.data = data; }

            public bool TryHeader(out uint tag, out int length)
            {
                tag = 0; length = 0;
                if (Remaining < 8) return false;
                tag = ReadUInt32();
                uint raw = ReadUInt32();
                length = raw > int.MaxValue ? Remaining : (int)raw;
                if (length > Remaining) length = Remaining;
                return true;
            }

            public uint ReadUInt32()
            {
                if (Remaining < 4) throw new EndOfStreamException();
                uint value = BitConverter.ToUInt32(data, Position);
                Position += 4;
                return value;
            }

            public int ReadInt32()
            {
                if (Remaining < 4) throw new EndOfStreamException();
                int value = BitConverter.ToInt32(data, Position);
                Position += 4;
                return value;
            }

            public float ReadSingle()
            {
                if (Remaining < 4) throw new EndOfStreamException();
                float value = BitConverter.ToSingle(data, Position);
                Position += 4;
                return value;
            }

            public byte[] ReadBytes(int count)
            {
                count = Mathf.Clamp(count, 0, Remaining);
                byte[] value = new byte[count];
                Buffer.BlockCopy(data, Position, value, 0, count);
                Position += count;
                return value;
            }

            public void Skip(int count) { Position = Mathf.Clamp(Position + count, 0, data.Length); }
        }

        sealed class DataElement
        {
            public uint type;
            public int components;
            public int stride;
            public byte[] data;
        }

        sealed class RawMesh
        {
            public int vertexCount;
            public int faceCount;
            public int primitiveType;
            public byte[] interleaved;
            public DataElement faces;
            public DataElement positions;
            public DataElement normals;
            public DataElement uv0;
            public float[] unpackMatrix;
        }
    }

    sealed class PodScene
    {
        public int frameCount;
        public int meshNodeCount;
        public readonly List<PodMesh> meshes = new List<PodMesh>();
        public readonly List<PodNode> nodes = new List<PodNode>();
        public readonly List<PodMaterial> materials = new List<PodMaterial>();
        public readonly List<string> textures = new List<string>();
    }

    sealed class PodMesh
    {
        public int vertexCount;
        public int faceCount;
        public int primitiveType;
        public float[] positions = Array.Empty<float>();
        public float[] normals = Array.Empty<float>();
        public float[] uv0 = Array.Empty<float>();
        public int[] indices = Array.Empty<int>();
        public float[] unpackMatrix;
    }

    sealed class PodNode
    {
        public string name;
        public int objectIndex = -1;
        public int materialIndex = -1;
        public int parentIndex = -1;
        public float[] position = Array.Empty<float>();
        public float[] rotation = Array.Empty<float>();
        public float[] scale = Array.Empty<float>();
    }

    sealed class PodMaterial
    {
        public string name;
        public int diffuseTextureIndex = -1;
        public float opacity = 1f;
        public Vector3 diffuse = Vector3.one;
    }
}
#endif
