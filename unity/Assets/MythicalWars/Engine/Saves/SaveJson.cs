using System;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace MythicalWars.Engine.Saves
{
    // Strict reading of save files: every field is required, unknown fields are errors; paths in messages are dotted.
    internal static class SaveJson
    {
        internal static JObject Load(string json)
        {
            try
            {
                using var reader = new JsonTextReader(new StringReader(json)) { DateParseHandling = DateParseHandling.None };
                var root = JObject.Load(reader, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
                while (reader.Read())
                {
                    // Reading to the end: text after the root object is an error of the reader.
                }
                return root;
            }
            catch (JsonReaderException e)
            {
                throw new SaveDataException($"{(string.IsNullOrEmpty(e.Path) ? "root" : e.Path)}: {e.Message}", e);
            }
        }

        internal static void CheckHeader(JObject root, string format, int version)
        {
            if (!(root["format"] is JValue { Type: JTokenType.String } name) || (string)name.Value != format)
                throw Error("format", $"\"{format}\" expected, found {Show(root["format"])}");
            if (!(root["version"] is JValue { Value: long number }) || number != version)
                throw Error("version", $"{version} expected, found {Show(root["version"])}");
        }

        internal static void CheckFields(JObject item, string path, string[] fields, string optionalField = null)
        {
            foreach (var property in item.Properties())
                if (Array.IndexOf(fields, property.Name) < 0 && property.Name != optionalField)
                    throw Error(Field(path, property.Name), $"unknown field, value {Show(property.Value)}");
            foreach (var name in fields)
                if (item[name] == null)
                    throw Error(Field(path, name), "field is missing");
        }

        internal static string Text(JObject item, string path, string name)
        {
            if (item[name] is JValue { Type: JTokenType.String } value)
                return (string)value.Value;
            throw Error(Field(path, name), $"string expected, found {Show(item[name])}");
        }

        internal static string NullableText(JObject item, string path, string name)
        {
            if (item[name] is JValue value && (value.Type == JTokenType.String || value.Type == JTokenType.Null))
                return (string)value.Value;
            throw Error(Field(path, name), $"string or null expected, found {Show(item[name])}");
        }

        // A non-empty string: IDs and keys.
        internal static string Id(JObject item, string path, string name)
        {
            if (item[name] is JValue { Type: JTokenType.String } value && ((string)value.Value).Length > 0)
                return (string)value.Value;
            throw Error(Field(path, name), $"non-empty string expected, found {Show(item[name])}");
        }

        internal static string IdItem(JToken token, string path)
        {
            if (token is JValue { Type: JTokenType.String } value && ((string)value.Value).Length > 0)
                return (string)value.Value;
            throw Error(path, $"non-empty string expected, found {Show(token)}");
        }

        internal static string NullableTextItem(JToken token, string path)
        {
            if (token is JValue value && (value.Type == JTokenType.String || value.Type == JTokenType.Null))
                return (string)value.Value;
            throw Error(path, $"string or null expected, found {Show(token)}");
        }

        internal static bool Flag(JObject item, string path, string name)
        {
            if (item[name] is JValue { Type: JTokenType.Boolean } value)
                return (bool)value.Value;
            throw Error(Field(path, name), $"boolean expected, found {Show(item[name])}");
        }

        internal static int Number(JObject item, string path, string name, int min, int max)
        {
            if (item[name] is JValue { Value: long number } && number >= min && number <= max)
                return (int)number;
            throw Error(Field(path, name), $"integer from {min} to {max} expected, found {Show(item[name])}");
        }

        internal static int? NullableNumber(JObject item, string path, string name, int min, int max)
        {
            if (item[name] is JValue { Type: JTokenType.Null })
                return null;
            if (item[name] is JValue { Value: long number } && number >= min && number <= max)
                return (int)number;
            throw Error(Field(path, name), $"null or integer from {min} to {max} expected, found {Show(item[name])}");
        }

        internal static uint Unsigned(JObject item, string path, string name)
        {
            if (item[name] is JValue { Value: long number } && number >= uint.MinValue && number <= uint.MaxValue)
                return (uint)number;
            throw Error(Field(path, name), $"integer from {uint.MinValue} to {uint.MaxValue} expected, found {Show(item[name])}");
        }

        internal static JObject Object(JObject item, string path, string name)
        {
            if (item[name] is JObject value)
                return value;
            throw Error(Field(path, name), $"object expected, found {Show(item[name])}");
        }

        internal static JObject NullableObject(JObject item, string path, string name)
        {
            if (item[name] is JValue { Type: JTokenType.Null })
                return null;
            return Object(item, path, name);
        }

        internal static JObject ObjectItem(JToken token, string path)
        {
            if (token is JObject value)
                return value;
            throw Error(path, $"object expected, found {Show(token)}");
        }

        internal static JArray List(JObject item, string path, string name, int max = int.MaxValue)
        {
            if (!(item[name] is JArray value))
                throw Error(Field(path, name), $"array expected, found {Show(item[name])}");
            if (value.Count > max)
                throw Error(Field(path, name), $"at most {max} items expected, found {value.Count}");
            return value;
        }

        internal static string Index(string path, int index)
        {
            return $"{path}[{index}]";
        }

        // A string value for writing: null becomes a JSON null.
        internal static JValue Value(string value)
        {
            return value == null ? JValue.CreateNull() : new JValue(value);
        }

        internal static JValue Value(int? value)
        {
            return value == null ? JValue.CreateNull() : new JValue(value.Value);
        }

        internal static string Write(JObject root)
        {
            return root.ToString(Formatting.None);
        }

        internal static string Field(string path, string name)
        {
            return path.Length == 0 ? name : $"{path}.{name}";
        }

        internal static SaveDataException Error(string path, string problem)
        {
            return new SaveDataException($"{path}: {problem}");
        }

        private static string Show(JToken token)
        {
            return token == null ? "nothing" : token.ToString(Formatting.None);
        }
    }
}
