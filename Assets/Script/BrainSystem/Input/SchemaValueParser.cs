using System;
using System.Collections.Generic;
using System.Globalization;

namespace BrainSystem.Input
{
    public enum InputValueType {Integer, Float, Boolean, String, Enum, FloatList, IntegerList}
    public static class SchemaValueParser
    {
        public static object Parse(
            string value,
            InputValueType type,
            IEnumerable<string> enumValues = null)
        {
            return ParseInternal(value, type, enumValues);
        }

        public static bool IsValidString(
            string value,
            InputValueType type,
            IEnumerable<string> enumValues = null)
        {
            return TryParse(value, type, enumValues, out _);
        }

        public static bool IsValidValue(
            object value,
            InputValueType type,
            IEnumerable<string> enumValues = null)
        {
            return IsValidValueInternal(value, type, enumValues);
        }

        private static object ParseInternal(
            string value,
            InputValueType type,
            IEnumerable<string> enumValues)
        {
            if (TryParse(value, type, enumValues, out object parsedValue))
                return parsedValue;

            throw new FormatException(
                $"Value '{value}' is not valid for schema type '{type}'.");
        }

        private static bool TryParse(
            string value,
            InputValueType type,
            IEnumerable<string> enumValues,
            out object parsedValue)
        {
            parsedValue = null;

            switch (type)
            {
                case InputValueType.Integer:
                    if (int.TryParse(
                            value,
                            NumberStyles.Integer,
                            CultureInfo.InvariantCulture,
                            out int integer))
                    {
                        parsedValue = integer;
                        return true;
                    }
                    return false;

                case InputValueType.Float:
                    if (float.TryParse(
                            value,
                            NumberStyles.Float | NumberStyles.AllowThousands,
                            CultureInfo.InvariantCulture,
                            out float floatingPoint)
                        && !float.IsNaN(floatingPoint) && !float.IsInfinity(floatingPoint))
                    {
                        parsedValue = floatingPoint;
                        return true;
                    }
                    return false;

                case InputValueType.Boolean:
                    if (bool.TryParse(value, out bool boolean))
                    {
                        parsedValue = boolean;
                        return true;
                    }
                    return false;

                case InputValueType.String:
                    parsedValue = value;
                    return true;

                case InputValueType.Enum:
                    if (Contains(enumValues, value))
                    {
                        parsedValue = value;
                        return true;
                    }
                    return false;

                case InputValueType.FloatList:
                    if (TryParseFloatList(value, out List<float> floatList))
                    {
                        parsedValue = floatList;
                        return true;
                    }
                    return false;

                case InputValueType.IntegerList:
                    if (TryParseIntegerList(value, out List<int> integerList))
                    {
                        parsedValue = integerList;
                        return true;
                    }
                    return false;

                default:
                    throw new NotSupportedException(
                        $"Unsupported schema value type '{type}'.");
            }
        }

        private static bool IsValidValueInternal(
            object value,
            InputValueType type,
            IEnumerable<string> enumValues)
        {
            if (value == null)
                return false;

            switch (type)
            {
                case InputValueType.Integer:
                    return value is int;
                case InputValueType.Float:
                    return value is float number && !float.IsNaN(number) && !float.IsInfinity(number);
                case InputValueType.Boolean:
                    return value is bool;
                case InputValueType.String:
                    return value is string;
                case InputValueType.Enum:
                    return value is string enumValue
                        && Contains(enumValues, enumValue);
                case InputValueType.FloatList:
                    if (!(value is List<float> floats)) return false;
                    foreach (float item in floats)
                        if (float.IsNaN(item) || float.IsInfinity(item)) return false;
                    return true;
                case InputValueType.IntegerList:
                    return value is List<int>;
                default:
                    throw new NotSupportedException(
                        $"Unsupported schema value type '{type}'.");
            }
        }

        private static bool Contains(
            IEnumerable<string> values,
            string value)
        {
            if (values == null)
                return false;

            foreach (string candidate in values)
            {
                if (candidate == value)
                    return true;
            }

            return false;
        }

        private static bool TryParseFloatList(
            string value,
            out List<float> result)
        {
            result = new List<float>();
            if (string.IsNullOrWhiteSpace(value))
                return true;

            foreach (string item in value.Split(','))
            {
                if (!float.TryParse(
                        item.Trim(),
                        NumberStyles.Float | NumberStyles.AllowThousands,
                        CultureInfo.InvariantCulture,
                        out float parsed) || float.IsNaN(parsed) || float.IsInfinity(parsed))
                {
                    result = null;
                    return false;
                }

                result.Add(parsed);
            }

            return true;
        }

        private static bool TryParseIntegerList(
            string value,
            out List<int> result)
        {
            result = new List<int>();
            if (string.IsNullOrWhiteSpace(value))
                return true;

            foreach (string item in value.Split(','))
            {
                if (!int.TryParse(
                        item.Trim(),
                        NumberStyles.Integer,
                        CultureInfo.InvariantCulture,
                        out int parsed))
                {
                    result = null;
                    return false;
                }

                result.Add(parsed);
            }

            return true;
        }
    }
}
