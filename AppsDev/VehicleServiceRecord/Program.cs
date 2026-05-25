using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace VehicleServiceRecords
{
    class Program
    {
        static string dataFolder  = "data";
        static string recordsFile = Path.Combine("data", "records.txt");
        static string auditFile   = Path.Combine("data", "audit.txt");
        static string reportFile  = Path.Combine("data", "report.txt");

        const char DELIM = '|';

        // ── Service type menu options ─────────────────────────────────────────
        static string[] serviceTypes = new string[]
        {
            "Oil Change",
            "Oil Filter Replacement",
            "Air Filter Replacement",
            "Tire Rotation",
            "Brake Inspection",
            "Battery Check / Replacement",
            "Soft PMS",
            "Heavy PMS",
            "Wheel Alignment",
            "Coolant Flush",
            "Transmission Service",
            "General Inspection"
        };

        static void Main(string[] args)
        {
            InitializeStorage();
            Log("SYSTEM", "Program started.");

            string choice = "";

            while (choice != "6")
            {
                Console.WriteLine();
                Console.WriteLine("===== VEHICLE SERVICE RECORD SYSTEM =====");
                Console.WriteLine("[1] Add Service Record");
                Console.WriteLine("[2] View / Search Records");
                Console.WriteLine("[3] Update Record");
                Console.WriteLine("[4] Delete Record");
                Console.WriteLine("[5] Generate Report");
                Console.WriteLine("[6] Exit");
                Console.Write("Enter choice: ");
                choice = Console.ReadLine().Trim();

                switch (choice)
                {
                    case "1": AddRecord();      break;
                    case "2": ViewRecords();    break;
                    case "3": UpdateRecord();   break;
                    case "4": DeleteRecord();   break;
                    case "5": GenerateReport(); break;
                    case "6":
                        Log("SYSTEM", "Program exited.");
                        Console.WriteLine("\nGoodbye!");
                        break;
                    default:
                        Console.WriteLine("\n[!] Invalid choice. Please enter 1-6.");
                        break;
                }
            }
        }

        // ══════════════════════════════════════════════════════════════════════
        //  INITIALIZE STORAGE
        // ══════════════════════════════════════════════════════════════════════
        static void InitializeStorage()
        {
            try
            {
                if (!Directory.Exists(dataFolder))
                    Directory.CreateDirectory(dataFolder);

                if (!File.Exists(recordsFile))
                    File.WriteAllText(recordsFile, "");

                if (!File.Exists(auditFile))
                    File.WriteAllText(auditFile, "");
            }
            catch (Exception ex)
            {
                Console.WriteLine("[ERROR] Storage init failed: " + ex.Message);
            }
        }

        // ══════════════════════════════════════════════════════════════════════
        //  ADD RECORD
        //  Format: ID|PlateNumber|OwnerName|ServiceType|Mechanic|CreatedAt|UpdatedAt|IsActive|Checksum
        // ══════════════════════════════════════════════════════════════════════
        static void AddRecord()
        {
            Console.WriteLine("\n----- Add Service Record -----");

            try
            {
                // ── Input ─────────────────────────────────────────────────────
                string plate    = PromptRequired("Plate Number (e.g. ABC-1234): ");
                string owner    = PromptRequired("Owner Name                  : ");
                string mechanic = PromptRequired("Mechanic Name               : ");

                // ── Service type selection ────────────────────────────────────
                string service = PickServiceType();
                if (service == null) return;

                // ── Generate simple ID ────────────────────────────────────────
                string id  = GenerateId();
                string now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

                string data =
                    id       + DELIM +
                    plate    + DELIM +
                    owner    + DELIM +
                    service  + DELIM +
                    mechanic + DELIM +
                    now      + DELIM +
                    now      + DELIM +
                    "true";

                string checksum = ComputeChecksum(data);

                StreamWriter writer = new StreamWriter(recordsFile, true);
                writer.WriteLine(data + DELIM + checksum);
                writer.Close();

                Console.WriteLine("\n[+] Record saved! Record ID: " + id);
                Log("ADD", "Record added. ID=" + id + " Plate=" + plate);
            }
            catch (Exception ex)
            {
                Console.WriteLine("[ERROR] Could not save record: " + ex.Message);
                Log("ERROR", "AddRecord failed: " + ex.Message);
            }
        }

        // ══════════════════════════════════════════════════════════════════════
        //  VIEW / SEARCH RECORDS
        // ══════════════════════════════════════════════════════════════════════
        static void ViewRecords()
        {
            Console.WriteLine("\n----- View / Search Records -----");
            Console.Write("Search by plate or owner (Enter to show all): ");
            string keyword = Console.ReadLine().Trim().ToLower();

            if (!File.Exists(recordsFile))
            {
                Console.WriteLine("[!] No records file found.");
                return;
            }

            try
            {
                StreamReader reader = new StreamReader(recordsFile);
                string line;
                int count = 0;

                Console.WriteLine();
                Console.WriteLine(
                    PadRight("ID",      8) + " " +
                    PadRight("Plate",   10) + " " +
                    PadRight("Owner",   20) + " " +
                    PadRight("Service", 28) + " " +
                    PadRight("Mechanic",16) + " " +
                    "Date");
                Console.WriteLine(new string('-', 100));

                while ((line = reader.ReadLine()) != null)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;

                    string[] f = line.Split(DELIM);
                    if (f.Length != 9)       continue;
                    if (f[7] != "true")      continue;   // skip inactive

                    // keyword filter
                    if (keyword != "" &&
                        !f[1].ToLower().Contains(keyword) &&
                        !f[2].ToLower().Contains(keyword))
                        continue;

                    Console.WriteLine(
                        PadRight(f[0], 8)  + " " +
                        PadRight(f[1], 10) + " " +
                        PadRight(f[2], 20) + " " +
                        PadRight(f[3], 28) + " " +
                        PadRight(f[4], 16) + " " +
                        f[5]);
                    count++;
                }

                reader.Close();

                Console.WriteLine(new string('-', 100));
                Console.WriteLine(count == 0 ? "No records found." : "Total: " + count + " record(s)");
                Log("READ", "ViewRecords. Keyword='" + keyword + "' Results=" + count);
            }
            catch (Exception ex)
            {
                Console.WriteLine("[ERROR] Could not read records: " + ex.Message);
                Log("ERROR", "ViewRecords failed: " + ex.Message);
            }
        }

        // ══════════════════════════════════════════════════════════════════════
        //  UPDATE RECORD
        // ══════════════════════════════════════════════════════════════════════
        static void UpdateRecord()
        {
            Console.WriteLine("\n----- Update Record -----");
            Console.Write("Enter Record ID to update: ");
            string targetId = Console.ReadLine().Trim().ToUpper();

            if (!File.Exists(recordsFile))
            {
                Console.WriteLine("[!] No records file found.");
                return;
            }

            try
            {
                List<string> allLines = new List<string>();
                bool found = false;

                StreamReader reader = new StreamReader(recordsFile);
                string line;

                while ((line = reader.ReadLine()) != null)
                {
                    if (string.IsNullOrWhiteSpace(line)) { allLines.Add(line); continue; }

                    string[] f = line.Split(DELIM);

                    if (f.Length != 9 || f[0] != targetId || f[7] != "true")
                    {
                        allLines.Add(line);
                        continue;
                    }

                    found = true;

                    Console.WriteLine("\nCurrent values:");
                    Console.WriteLine("  Plate    : " + f[1]);
                    Console.WriteLine("  Owner    : " + f[2]);
                    Console.WriteLine("  Service  : " + f[3]);
                    Console.WriteLine("  Mechanic : " + f[4]);
                    Console.WriteLine("\nPress Enter to keep the current value.");

                    string newPlate    = PromptOptional("New Plate Number : ", f[1]);
                    string newOwner    = PromptOptional("New Owner Name   : ", f[2]);
                    string newMechanic = PromptOptional("New Mechanic     : ", f[4]);

                    // Re-pick service type or keep current
                    Console.Write("Change service type? (y/n): ");
                    string changeService = Console.ReadLine().Trim().ToLower();
                    string newService = f[3];
                    if (changeService == "y")
                    {
                        newService = PickServiceType();
                        if (newService == null) newService = f[3];
                    }

                    string updatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

                    string updatedData =
                        f[0]         + DELIM +
                        newPlate     + DELIM +
                        newOwner     + DELIM +
                        newService   + DELIM +
                        newMechanic  + DELIM +
                        f[5]         + DELIM +
                        updatedAt    + DELIM +
                        "true";

                    string newChecksum = ComputeChecksum(updatedData);
                    allLines.Add(updatedData + DELIM + newChecksum);

                    Console.WriteLine("\n[+] Record updated.");
                    Log("UPDATE", "Record updated. ID=" + targetId);
                }

                reader.Close();

                if (!found)
                {
                    Console.WriteLine("[!] Record not found or already inactive.");
                    return;
                }

                StreamWriter writer = new StreamWriter(recordsFile, false);
                foreach (string l in allLines)
                    writer.WriteLine(l);
                writer.Close();
            }
            catch (Exception ex)
            {
                Console.WriteLine("[ERROR] Could not update record: " + ex.Message);
                Log("ERROR", "UpdateRecord failed: " + ex.Message);
            }
        }

        // ══════════════════════════════════════════════════════════════════════
        //  DELETE RECORD
        // ══════════════════════════════════════════════════════════════════════
        static void DeleteRecord()
        {
            Console.WriteLine("\n----- Delete Record -----");
            Console.Write("Enter Record ID to delete: ");
            string targetId = Console.ReadLine().Trim().ToUpper();

            Console.Write("Hard delete? Permanently removes the record (y/n): ");
            bool hardDelete = Console.ReadLine().Trim().ToLower() == "y";

            if (!File.Exists(recordsFile))
            {
                Console.WriteLine("[!] No records file found.");
                return;
            }

            try
            {
                List<string> allLines = new List<string>();
                bool found = false;

                StreamReader reader = new StreamReader(recordsFile);
                string line;

                while ((line = reader.ReadLine()) != null)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;

                    string[] f = line.Split(DELIM);

                    if (f.Length != 9 || f[0] != targetId || f[7] != "true")
                    {
                        allLines.Add(line);
                        continue;
                    }

                    found = true;

                    if (hardDelete)
                    {
                        Console.WriteLine("[+] Record permanently deleted.");
                        Log("DELETE_HARD", "Hard delete. ID=" + targetId);
                    }
                    else
                    {
                        string updatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                        string updatedData =
                            f[0] + DELIM + f[1] + DELIM + f[2] + DELIM +
                            f[3] + DELIM + f[4] + DELIM + f[5] + DELIM +
                            updatedAt + DELIM + "false";

                        allLines.Add(updatedData + DELIM + ComputeChecksum(updatedData));
                        Console.WriteLine("[+] Record marked as inactive.");
                        Log("DELETE_SOFT", "Soft delete. ID=" + targetId);
                    }
                }

                reader.Close();

                if (!found)
                {
                    Console.WriteLine("[!] Record not found or already inactive.");
                    return;
                }

                StreamWriter writer = new StreamWriter(recordsFile, false);
                foreach (string l in allLines)
                    writer.WriteLine(l);
                writer.Close();
            }
            catch (Exception ex)
            {
                Console.WriteLine("[ERROR] Could not delete record: " + ex.Message);
                Log("ERROR", "DeleteRecord failed: " + ex.Message);
            }
        }

        // ══════════════════════════════════════════════════════════════════════
        //  GENERATE REPORT
        // ══════════════════════════════════════════════════════════════════════
        static void GenerateReport()
        {
            Console.WriteLine("\n----- Generating Report -----");

            if (!File.Exists(recordsFile))
            {
                Console.WriteLine("[!] No records file found.");
                return;
            }

            try
            {
                int totalActive   = 0;
                int totalInactive = 0;
                Dictionary<string, int> serviceCount = new Dictionary<string, int>();
                List<string[]> activeRecords = new List<string[]>();

                StreamReader reader = new StreamReader(recordsFile);
                string line;

                while ((line = reader.ReadLine()) != null)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    string[] f = line.Split(DELIM);
                    if (f.Length != 9) continue;

                    if (f[7] == "true")
                    {
                        totalActive++;
                        if (!serviceCount.ContainsKey(f[3]))
                            serviceCount[f[3]] = 0;
                        serviceCount[f[3]]++;
                        activeRecords.Add(f);
                    }
                    else
                    {
                        totalInactive++;
                    }
                }

                reader.Close();

                // Sort newest first
                activeRecords.Sort(delegate(string[] a, string[] b) {
                    return string.Compare(b[5], a[5]);
                });

                StringBuilder sb = new StringBuilder();
                string time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

                sb.AppendLine("===== VEHICLE SERVICE RECORDS REPORT =====");
                sb.AppendLine("Generated : " + time);
                sb.AppendLine();
                sb.AppendLine("SUMMARY");
                sb.AppendLine("  Active Records   : " + totalActive);
                sb.AppendLine("  Inactive Records : " + totalInactive);
                sb.AppendLine("  Total            : " + (totalActive + totalInactive));
                sb.AppendLine();
                sb.AppendLine("RECORDS BY SERVICE TYPE");
                sb.AppendLine(new string('-', 40));
                foreach (KeyValuePair<string, int> kv in serviceCount)
                    sb.AppendLine("  " + PadRight(kv.Key, 30) + ": " + kv.Value);
                sb.AppendLine();
                sb.AppendLine("5 MOST RECENT RECORDS");
                sb.AppendLine(new string('-', 40));
                int shown = 0;
                foreach (string[] r in activeRecords)
                {
                    if (shown >= 5) break;
                    sb.AppendLine("  ID       : " + r[0]);
                    sb.AppendLine("  Plate    : " + r[1]);
                    sb.AppendLine("  Owner    : " + r[2]);
                    sb.AppendLine("  Service  : " + r[3]);
                    sb.AppendLine("  Mechanic : " + r[4]);
                    sb.AppendLine("  Date     : " + r[5]);
                    sb.AppendLine(new string('-', 40));
                    shown++;
                }

                string reportText = sb.ToString();
                Console.WriteLine(reportText);

                StreamWriter writer = new StreamWriter(reportFile, false);
                writer.Write(reportText);
                writer.Close();

                Console.WriteLine("[+] Report saved to: " + reportFile);
                Log("REPORT", "Report generated. Active=" + totalActive);
            }
            catch (Exception ex)
            {
                Console.WriteLine("[ERROR] Report failed: " + ex.Message);
                Log("ERROR", "GenerateReport failed: " + ex.Message);
            }
        }

        // ══════════════════════════════════════════════════════════════════════
        //  SERVICE TYPE PICKER
        //  Shows a numbered list and returns the chosen service name.
        // ══════════════════════════════════════════════════════════════════════
        static string PickServiceType()
        {
            Console.WriteLine("\nSelect service type:");
            for (int i = 0; i < serviceTypes.Length; i++)
                Console.WriteLine("  [" + (i + 1) + "] " + serviceTypes[i]);

            while (true)
            {
                Console.Write("Enter number (1-" + serviceTypes.Length + "): ");
                string input = Console.ReadLine().Trim();
                int pick;

                if (int.TryParse(input, out pick) && pick >= 1 && pick <= serviceTypes.Length)
                    return serviceTypes[pick - 1];

                Console.WriteLine("[!] Invalid choice. Enter a number between 1 and " + serviceTypes.Length + ".");
            }
        }

        // ══════════════════════════════════════════════════════════════════════
        //  AUDIT LOGGER
        // ══════════════════════════════════════════════════════════════════════
        static void Log(string action, string details)
        {
            try
            {
                StreamWriter writer = new StreamWriter(auditFile, true);
                writer.WriteLine(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") +
                    " | " + PadRight(action, 12) + " | " + details);
                writer.Close();
            }
            catch { }
        }

        // ══════════════════════════════════════════════════════════════════════
        //  SIMPLE ID GENERATOR
        //  Format: VS-001, VS-002, VS-003 ...
        //  Counts existing lines in the file to get the next number.
        // ══════════════════════════════════════════════════════════════════════
        static string GenerateId()
        {
            int count = 0;
            if (File.Exists(recordsFile))
            {
                StreamReader reader = new StreamReader(recordsFile);
                while (reader.ReadLine() != null) count++;
                reader.Close();
            }
            return "VS-" + (count + 1).ToString("D3");
        }

        // ══════════════════════════════════════════════════════════════════════
        //  CHECKSUM
        // ══════════════════════════════════════════════════════════════════════
        static string ComputeChecksum(string data)
        {
            int sum = 0;
            foreach (char c in data)
                sum = (sum + (int)c) % 9999;
            return sum.ToString("D4");
        }

        // ── Helpers ───────────────────────────────────────────────────────────
        static string PromptRequired(string prompt)
        {
            string val = "";
            while (string.IsNullOrWhiteSpace(val))
            {
                Console.Write(prompt);
                val = Console.ReadLine().Trim();
                if (string.IsNullOrWhiteSpace(val))
                    Console.WriteLine("[!] This field cannot be empty.");
            }
            return val;
        }

        static string PromptOptional(string prompt, string current)
        {
            Console.Write(prompt);
            string val = Console.ReadLine().Trim();
            return string.IsNullOrWhiteSpace(val) ? current : val;
        }

        static string PadRight(string s, int len)
        {
            if (s == null) s = "";
            return s.Length >= len ? s.Substring(0, len) : s.PadRight(len);
        }
    }
}