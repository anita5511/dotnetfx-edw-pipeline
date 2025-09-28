using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Newtonsoft.Json;
using Parquet;
using Parquet.Data;
using Parquet.Schema;

namespace Edw.Etl
{
    public static class Transformer
    {
        public static void Run(string jsonlPath, string parquetOut)
        {
            var rows = new List<Dictionary<string, object?>>();
            using (var sr = new StreamReader(jsonlPath))
            {
                string? line;
                while ((line = sr.ReadLine()) != null)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    var obj = JsonConvert.DeserializeObject<Dictionary<string, object?>>(line);
                    if (obj != null) rows.Add(obj);
                }
            }

            var ts = new DataField<DateTimeOffset>("ts");
            var userId = new DataField<int>("user_id");
            var evt = new DataField<string>("event");
            var country = new DataField<string>("country");
            var amount = new DataField<double>("amount");

            var schema = new ParquetSchema(ts, userId, evt, country, amount);

            Directory.CreateDirectory(Path.GetDirectoryName(parquetOut)!);
            using (var fs = File.Create(parquetOut))
            using (var writer = new ParquetWriter(schema, fs))
            {
                var group = new ParquetRowGroupWriter(writer);
                group.WriteColumn(new DataColumn(ts, Get<DateTimeOffset>(rows, "ts", s => DateTimeOffset.Parse(s.ToString()!, null, DateTimeStyles.AdjustToUniversal))));
                group.WriteColumn(new DataColumn(userId, Get<int>(rows, "user_id", s => Convert.ToInt32(s))));
                group.WriteColumn(new DataColumn(evt, Get<string>(rows, "event", s => s?.ToString() ?? "")));
                group.WriteColumn(new DataColumn(country, Get<string>(rows, "country", s => s?.ToString() ?? "")));
                group.WriteColumn(new DataColumn(amount, Get<double>(rows, "amount", s => Convert.ToDouble(s ?? 0))));
            }

            // extra: write split dim/fact files
            WriteDimUser(rows, Path.Combine(Path.GetDirectoryName(parquetOut)!, "dim_user.parquet"));
            WriteFact(rows, Path.Combine(Path.GetDirectoryName(parquetOut)!, "fact_events.parquet"));
        }

        private static Array Get<T>(List<Dictionary<string, object?>> rows, string key, Func<object?, T> conv)
        {
            var arr = new T[rows.Count];
            for (int i = 0; i < rows.Count; i++)
                arr[i] = conv(rows[i].TryGetValue(key, out var v) ? v : default);
            return arr;
        }

        private static void WriteDimUser(List<Dictionary<string, object?>> rows, string path)
        {
            var set = new HashSet<int>();
            var uid = new List<int>();
            var ctry = new List<string>();

            foreach (var r in rows)
            {
                int u = Convert.ToInt32(r["user_id"]);
                if (set.Add(u))
                {
                    uid.Add(u);
                    ctry.Add(r["country"]?.ToString() ?? "");
                }
            }

            var schema = new ParquetSchema(new DataField<int>("user_id"), new DataField<string>("country"));
            using (var fs = File.Create(path))
            using (var writer = new ParquetWriter(schema, fs))
            {
                var group = new ParquetRowGroupWriter(writer);
                group.WriteColumn(new DataColumn(new DataField<int>("user_id"), uid.ToArray()));
                group.WriteColumn(new DataColumn(new DataField<string>("country"), ctry.ToArray()));
            }
        }

        private static void WriteFact(List<Dictionary<string, object?>> rows, string path)
        {
            var ts = new List<DateTimeOffset>();
            var uid = new List<int>();
            var evt = new List<string>();
            var amt = new List<double>();

            foreach (var r in rows)
            {
                ts.Add(DateTimeOffset.Parse(r["ts"]!.ToString()!, null, DateTimeStyles.AdjustToUniversal));
                uid.Add(Convert.ToInt32(r["user_id"]));
                evt.Add(r["event"]?.ToString() ?? "");
                amt.Add(Convert.ToDouble(r["amount"] ?? 0));
            }

            var schema = new ParquetSchema(
                new DataField<DateTimeOffset>("ts"),
                new DataField<int>("user_id"),
                new DataField<string>("event"),
                new DataField<double>("amount")
            );

            using (var fs = File.Create(path))
            using (var writer = new ParquetWriter(schema, fs))
            {
                var group = new ParquetRowGroupWriter(writer);
                group.WriteColumn(new DataColumn(new DataField<DateTimeOffset>("ts"), ts.ToArray()));
                group.WriteColumn(new DataColumn(new DataField<int>("user_id"), uid.ToArray()));
                group.WriteColumn(new DataColumn(new DataField<string>("event"), evt.ToArray()));
                group.WriteColumn(new DataColumn(new DataField<double>("amount"), amt.ToArray()));
            }
        }
    }
}