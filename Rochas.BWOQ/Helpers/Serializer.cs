using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Rochas.SqlWrapper.Helpers;

namespace Rochas.BWOQ.Helpers
{
    public partial class Serializer
    {
        public static string SerializeCSV(IList sourceObject)
        {
            decimal fakeNum = 0;
            StringBuilder result = new StringBuilder();
            if ((sourceObject != null) && (sourceObject.Count > 0))
            {
                var objProps = Reflector.GetObjectProps(sourceObject[0]);
                var columnMapping = EntityReflector.GetColumnMapping(sourceObject[0].GetType());
                foreach (var prp in objProps)
                    result.Append(string.Concat(
                        columnMapping.TryGetValue(prp.Name, out var columnName) ? columnName : prp.Name, ";"));
                result.Remove(result.Length - 1, 1);
                result.AppendLine();
                foreach (var src in sourceObject)
                {
                    var ObjPropValues = Reflector.GetObjectPropValues(src, objProps);
                    foreach (var prpVal in ObjPropValues)
                    {
                        if (prpVal != null)
                        {
                            var objPrpValue = prpVal.ToString();
                            if (decimal.TryParse(prpVal.ToString(), out fakeNum))
                                objPrpValue = objPrpValue.Replace(".", string.Empty).Replace(",", ".");
                            result.Append(string.Concat(objPrpValue.ToString(), ";"));
                        }
                        else
                            result.Append("null;");
                    }
                    result.Remove(result.Length - 1, 1);
                    result.AppendLine();
                }
            }
            return result.ToString();
        }
        public static object[] DeserializeCSV(string serialObject, Type objectType)
        {
            List<object> result = new List<object>();
            StringReader csvReader = new StringReader(serialObject);
            string[] headerColumns = csvReader.ReadLine().Split(';');
            string valueRow = string.Empty;
            string[] valueCols = new string[0];
            while (valueRow != null)
            {
                valueRow = csvReader.ReadLine();
                if (valueRow != null)
                {
                    valueCols = valueRow.Split(';');
                    object resultItem = Activator.CreateInstance(objectType);
                    int counter = 0;
                    foreach (var hedCol in headerColumns)
                    {
                        if (counter < valueCols.Length)
                        {
                            var hedProp = ResolvePropertyByColumnName(objectType, hedCol);

                            if (hedProp != null)
                            {
                                var colValue = valueCols[counter];
                                var typedValue = Reflector.GetTypedValue(hedProp.PropertyType, colValue);
                                hedProp.SetValue(resultItem, typedValue, null);
                            }
                            counter++;
                        }
                        else
                            break;
                    }
                    result.Add(resultItem);
                }
            }
            
            return result.ToArray();
        }

        private static PropertyInfo ResolvePropertyByColumnName(Type objectType, string columnName)
        {
            var direct = objectType.GetProperty(columnName);
            if (direct != null) return direct;

            var columnMapping = EntityReflector.GetColumnMapping(objectType);
            var propertyName = columnMapping
                               .FirstOrDefault(kvp => kvp.Value.Equals(columnName, StringComparison.OrdinalIgnoreCase))
                               .Key;

            return propertyName == null ? null : objectType.GetProperty(propertyName);
        }
    }
}
