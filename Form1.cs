using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.Entity.Core.Metadata.Edm;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using CsharpHttpHelper;
using shujucaiji;
using System.Net;
using CsharpHttpHelper.Enum;
using System.Data.SQLite;
using DevExpress.XtraGrid.Views.BandedGrid;
using Newtonsoft.Json.Linq;
namespace CPfx
{
    //本程序，甲方说是自己学习编程代码自用的，不用于任何违法的目标，不传播，不进行犯罪行为。甲方使用人微信lala1515989
  

    public partial class Form1 : DevExpress.XtraEditors.XtraForm
    {
        string connectionString = "Data Source=data.db;Version=3;";
        DataTable dta=new DataTable();
        twodt _twodt = new twodt();
        // ★★★ 新增：全局变量，存储从0点到选择时间点的完整数据 ★★★
        private Shujucaiji alljson = null;
        bool isreal = true;

        // ★★★ 新增：存储过滤后的数据源 ★★★
        private Shujucaiji _filteredDataSource = null;
        private bool _useFilteredData = false;

        public Form1()
        {
            InitializeComponent();
        }


        #region 获取http

        /// <summary>
        /// 通用的HTTP请求方法
        /// </summary>
        /// <param name="url">请求URL</param>
        /// <returns>响应的HTML内容</returns>
        private string ExecuteHttpRequest(string url)
        {
            try
            {
                HttpHelper helper = new HttpHelper();
                HttpItem item1 = new HttpItem()
                {
                    URL = url,
                 ProxyIp = "127.0.0.1:10809",
                    UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/137.0.0.0 Safari/537.36 Edg/137.0.0.0",
                    Accept = "text/html,application/xhtml+xml,application/xml;q=0.9,image/avif,image/webp,image/apng,*/*;q=0.8,application/signed-exchange;v=b3;q=0.7",
                    AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
                    Expect100Continue = false,
                };

                item1.Header.Add("Accept-Encoding: gzip, deflate, br");
                HttpResult res = helper.GetHtml(item1);
                return res.Html;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"HTTP请求失败: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// 获取实时数据
        /// </summary>
        /// <returns>返回Shujucaiji对象，如果获取失败则返回null</returns>
        private Shujucaiji GetRealtimeData()
        {
            try
            {
                string url = "https://1689635.com/api/CQShiCai/getBaseCQShiCaiList.do?lotCode=10036";
                string html = ExecuteHttpRequest(url);
                return (Shujucaiji)HttpHelper.JsonToObject<Shujucaiji>(html);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"获取实时数据失败: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// 获取指定日期的数据
        /// </summary>
        /// <param name="date">指定的日期</param>
        /// <returns>返回Shujucaiji对象，如果获取失败则返回null</returns>
        private Shujucaiji GetDataByDate(DateTime date)
        {
            try
            {
                string dateStr = date.ToString("yyyy-MM-dd");
                string url = $"https://1689635.com/api/CQShiCai/getBaseCQShiCaiList.do?date={dateStr}&lotCode=10036";
                string html = ExecuteHttpRequest(url);
                return (Shujucaiji)HttpHelper.JsonToObject<Shujucaiji>(html);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"获取{date:yyyy-MM-dd}数据失败: {ex.Message}");
                return null;
            }
        }




        #endregion


        // ★★★ 3. 新增：获取从0点到选择时间点的完整数据 ★★★
        private Shujucaiji GetAllDataFromStartToSelectedTime(DateTime targetDate, int targetHour, int maxPeriods)
        {
            try
            {
                // 获取当天完整数据
                Shujucaiji originalData = GetDataByDate(targetDate);

                if (originalData?.result?.data == null || originalData.result.data.Count == 0)
                {
                    System.Diagnostics.Debug.WriteLine($"未获取到{targetDate:yyyy-MM-dd}的完整数据");
                    return null;
                }

                // 找到选择时间段的最后一期时间
                DateTime endTime = DateTime.MinValue;

                if (maxPeriods <= 0)
                {
                    // 选择了"全部"，取该小时的最后一期
                    var hourData = originalData.result.data
                        .Where(x => !string.IsNullOrEmpty(x.preDrawTime))
                        .Where(x =>
                        {
                            try
                            {
                                DateTime drawTime = DateTime.ParseExact(x.preDrawTime, "yyyy-MM-dd HH:mm:ss", null);
                                return drawTime.Hour == targetHour;
                            }
                            catch { return false; }
                        })
                        .OrderByDescending(x => x.preDrawIssue)
                        .FirstOrDefault();

                    if (hourData != null)
                    {
                        DateTime.TryParseExact(hourData.preDrawTime, "yyyy-MM-dd HH:mm:ss", null,
                            System.Globalization.DateTimeStyles.None, out endTime);
                    }
                }
                else
                {
                    // 选择了具体期数，找到该小时前N期的最后一期时间
                    var hourData = originalData.result.data
                        .Where(x => !string.IsNullOrEmpty(x.preDrawTime))
                        .Where(x =>
                        {
                            try
                            {
                                DateTime drawTime = DateTime.ParseExact(x.preDrawTime, "yyyy-MM-dd HH:mm:ss", null);
                                return drawTime.Hour == targetHour;
                            }
                            catch { return false; }
                        })
                        .OrderBy(x => x.preDrawIssue)
                        .Take(maxPeriods)
                        .OrderByDescending(x => x.preDrawIssue)
                        .FirstOrDefault();

                    if (hourData != null)
                    {
                        DateTime.TryParseExact(hourData.preDrawTime, "yyyy-MM-dd HH:mm:ss", null,
                            System.Globalization.DateTimeStyles.None, out endTime);
                    }
                }

                if (endTime == DateTime.MinValue)
                {
                    System.Diagnostics.Debug.WriteLine("无法确定结束时间");
                    return originalData; // 返回完整数据作为备选
                }

                // 过滤从0点到选择时间点的所有数据
                var allFilteredData = originalData.result.data
                    .Where(x => !string.IsNullOrEmpty(x.preDrawTime))
                    .Where(x =>
                    {
                        try
                        {
                            DateTime drawTime = DateTime.ParseExact(x.preDrawTime, "yyyy-MM-dd HH:mm:ss", null);
                            return drawTime.Date == targetDate && drawTime <= endTime;
                        }
                        catch { return false; }
                    })
                    .OrderBy(x => x.preDrawIssue)
                    .ToList();

                // 组装返回数据
                Shujucaiji result = new Shujucaiji();
                result.result = new Result();
                result.result.data = allFilteredData;

                System.Diagnostics.Debug.WriteLine($"alljson范围: {targetDate:yyyy-MM-dd} 00:00:00 到 {endTime:yyyy-MM-dd HH:mm:ss}");
                System.Diagnostics.Debug.WriteLine($"alljson数据量: {allFilteredData.Count}条");

                return result;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"获取完整数据时发生错误: {ex.Message}");
                return null;
            }
        }


        #region 过滤数据
        /// <summary>
        /// 修复版本1：取最早的N期数据
        /// </summary>
        private Shujucaiji GetFilteredDataByDateHourPeriod(DateTime targetDate, int targetHour, int maxPeriods)
        {
            try
            {
                // 第一步：根据日期获取完整的objjson数据
                Shujucaiji originalData = GetDataByDate(targetDate);

                if (originalData?.result?.data == null || originalData.result.data.Count == 0)
                {
                    System.Diagnostics.Debug.WriteLine($"未获取到{targetDate:yyyy-MM-dd}的数据");
                    return null;
                }

                // 第二步：根据小时过滤数据
                var hourFilteredData = originalData.result.data
                    .Where(x =>
                    {
                        if (!string.IsNullOrEmpty(x.preDrawTime))
                        {
                            try
                            {
                                DateTime drawTime = DateTime.ParseExact(x.preDrawTime, "yyyy-MM-dd HH:mm:ss", null);
                                return drawTime.Hour == targetHour;
                            }
                            catch
                            {
                                return false;
                            }
                        }
                        return false;
                    })
                    .ToList();

                System.Diagnostics.Debug.WriteLine($"按{targetHour}时过滤后的数据：{hourFilteredData.Count}条");

                if (hourFilteredData.Count == 0)
                {
                    return null;
                }

                // ★★★ 修复：第三步：根据期数过滤数据 - 取最早的N期 ★★★
                List<Datum> finalFilteredData;

                if (maxPeriods <= 0) // 0或负数表示获取全部数据
                {
                    finalFilteredData = hourFilteredData
                        .OrderBy(x => x.preDrawIssue) // 按期号正序排列
                        .ToList();
                }
                else
                {
                    // ★★★ 修复：取最早的N期数据 ★★★
                    finalFilteredData = hourFilteredData
                        .OrderBy(x => x.preDrawIssue)    // ✅ 正序：最早的在前
                        .Take(maxPeriods)                // ✅ 取前N期 = 取最早N期
                        .ToList();                       // ✅ 保持正序排列
                }

                System.Diagnostics.Debug.WriteLine($"按期数过滤后的最终数据：{finalFilteredData.Count}条");

                // 第四步：重新组装成objjson格式
                Shujucaiji filteredObjJson = new Shujucaiji();
                filteredObjJson.result = new Result();
                filteredObjJson.result.data = finalFilteredData;

                // 输出详细的过滤结果信息
                if (finalFilteredData.Count > 0)
                {
                    var firstItem = finalFilteredData.First();
                    var lastItem = finalFilteredData.Last();
                    System.Diagnostics.Debug.WriteLine($"过滤结果 - 日期:{targetDate:yyyy-MM-dd}, 小时:{targetHour}时, 期数:{maxPeriods}期");
                    System.Diagnostics.Debug.WriteLine($"数据范围 - 从期号:{firstItem.preDrawIssue} 到期号:{lastItem.preDrawIssue}");
                    System.Diagnostics.Debug.WriteLine($"时间范围 - 从:{firstItem.preDrawTime} 到:{lastItem.preDrawTime}");
                }

                return filteredObjJson;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"过滤数据时发生错误: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// 从UI控件获取过滤参数并执行数据过滤
        /// </summary>
        /// <returns>过滤后的Shujucaiji对象</returns>
        private Shujucaiji GetFilteredDataFromUI()
        {
            try
            {
                // 从UI控件获取参数
                DateTime selectedDate = dateTimePicker1.Value.Date;

                string selectedHourText = comboBoxEdithour.EditValue?.ToString() ?? $"{DateTime.Now.Hour}时";
                int selectedHour = int.Parse(selectedHourText.Replace("时", ""));

                string selectedPeriodText = comboBoxEdit1.EditValue?.ToString() ?? "全部";
                int maxPeriods = selectedPeriodText == "全部" ? 0 : int.Parse(selectedPeriodText.Replace("期", ""));

                System.Diagnostics.Debug.WriteLine($"UI参数 - 日期:{selectedDate:yyyy-MM-dd}, 小时:{selectedHour}时, 期数:{selectedPeriodText}");

                // ★★★ 新增：同时获取alljson数据（从0点到选择时间点的完整数据） ★★★
                var filteredData = GetFilteredDataByDateHourPeriod(selectedDate, selectedHour, maxPeriods);

                if (filteredData != null)
                {
                    // 设置alljson：获取从0点到选择时间点的所有数据
                    alljson = GetAllDataFromStartToSelectedTime(selectedDate, selectedHour, maxPeriods);
                    System.Diagnostics.Debug.WriteLine($"alljson数据量: {alljson?.result?.data?.Count ?? 0}");
                }

                return filteredData;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"从UI获取过滤参数时发生错误: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// 验证过滤后的数据并显示统计信息
        /// </summary>
        /// <param name="filteredData">过滤后的数据</param>
        /// <param name="showMessageBox">是否显示消息框</param>
        /// <returns>数据是否有效</returns>
        private bool ValidateAndShowFilteredDataInfo(Shujucaiji filteredData, bool showMessageBox = false)
        {
            if (filteredData?.result?.data == null || filteredData.result.data.Count == 0)
            {
                if (showMessageBox)
                {
                    string selectedHour = comboBoxEdithour.EditValue?.ToString() ?? "未知";
                    string selectedPeriod = comboBoxEdit1.EditValue?.ToString() ?? "未知";
                    string selectedDate = dateTimePicker1.Value.ToString("yyyy-MM-dd");

                
                }
                return false;
            }

            if (showMessageBox)
            {
                // 计算统计信息
                var data = filteredData.result.data;
                var firstItem = data.First();
                var lastItem = data.Last();

                string selectedDate = dateTimePicker1.Value.ToString("yyyy-MM-dd");
                string selectedHour = comboBoxEdithour.EditValue?.ToString() ?? "未知";
                string selectedPeriod = comboBoxEdit1.EditValue?.ToString() ?? "未知";

               
            }

            return true;
        }




        #endregion


        public DataTable 统计频次含时段(Shujucaiji 数据采集对象)
        {


            // 创建一个新的DataTable
            DataTable 频次表 = new DataTable();
            频次表.Columns.Add("数字", typeof(int));
            频次表.Columns.Add("总频次", typeof(int));
            for (int i = 0; i < 24; i++)
            {
                频次表.Columns.Add($"{i}时", typeof(int));
            }
            // 添加当前小时的4个分组列
            for (int i = 1; i <= 4; i++)
            {
                频次表.Columns.Add($"{i * 12}期", typeof(int));
            }
            // 添加当前小时的12个分组列
            for (int i = 1; i <= 8; i++)
            {
                频次表.Columns.Add($"新{i * 6}期", typeof(int));
            }




            // 初始化计数器
            int[,] 频次计数器 = new int[10, 37];
            for (int i = 0; i < 10; i++)
            {
                for (int j = 0; j < 37; j++)
                {
                    频次计数器[i, j] = 0;
                }
            }
            int currentHour = 0;
            if (isreal)
            {
                currentHour = DateTime.Now.Hour;
            }
            else
            {
                // ★★★ 关键修改：使用智能识别的分析基准小时，而不是系统当前小时 ★★★
                currentHour = GetAnalysisHour(数据采集对象);
            }


            // 遍历数据项
            foreach (var 数据项 in 数据采集对象.result.data)
            {
                // 解析preDrawCode的结构
                string[] 数字字符串数组 = 数据项.preDrawCode.Split(',');
                DateTime drawTime = DateTime.ParseExact(数据项.preDrawTime, "yyyy-MM-dd HH:mm:ss", null);

                int drawHour = drawTime.Hour;
                int currentHourGroup = (drawTime.Minute * 60 + drawTime.Second) / (15 * 60); // 计算当前小时的分组


                foreach (string 数字字符串 in 数字字符串数组)
                {
                    int 数字 = int.Parse(数字字符串);
                    频次计数器[数字, drawTime.Hour]++;
                    频次计数器[数字, 24]++; // 统计总频次

                    if (drawHour == currentHour) // 仅在当前小时增加分组频次
                    {
                        频次计数器[数字, 25 + currentHourGroup]++; // 统计当前小时的分组频次
                    }



                }
            }

            // 第二轮统计也需要同样修改
    foreach (var 数据项 in 数据采集对象.result.data)
    {
        string[] 数字字符串数组 = 数据项.preDrawCode.Split(',');
        DateTime drawTime = DateTime.ParseExact(数据项.preDrawTime, "yyyy-MM-dd HH:mm:ss", null);

        int drawHour = drawTime.Hour;
        int currentHourGroup = (drawTime.Minute * 60 + drawTime.Second) / (450);

        // ★★★ 关键修改：去重处理 ★★★
        HashSet<int> 唯一数字集合 = new HashSet<int>();
        foreach (string 数字字符串 in 数字字符串数组)
        {
            int 数字 = int.Parse(数字字符串);
            唯一数字集合.Add(数字);
        }

        foreach (int 数字 in 唯一数字集合)
        {
            if (drawHour == currentHour)
            {
                频次计数器[数字, 29 + currentHourGroup]++;
            }
        }
    }





            // 将计数器的结果添加到DataTable
            for (int i = 0; i < 10; i++)
            {
                DataRow 新行 = 频次表.NewRow();
                新行["数字"] = i;
                新行[1] = 频次计数器[i, 24];
                for (int j = 0; j < 24; j++)
                {
                    新行[j + 2] = 频次计数器[i, j];
                }

                for (int j = 0; j < 12; j++)
                {
                    新行[j + 26] = 频次计数器[i, 25 + j]; // 添加当前小时的分组频次
                }


                频次表.Rows.Add(新行);
            }







            return (频次表);




        }

        public DataTable 统计频次(Shujucaiji 数据采集对象)
        {
            // 创建一个新的DataTable
            DataTable 频次表 = new DataTable();
            频次表.Columns.Add("数字", typeof(int));
            频次表.Columns.Add("总频次", typeof(int));
            for (int i = 0; i < 24; i++)
            {
                频次表.Columns.Add($"{i}时", typeof(int));
            }
            // 添加当前小时的4个分组列
            for (int i = 1; i <= 4; i++)
            {
                频次表.Columns.Add($"{i * 12}期", typeof(int));
            }
            
            // 初始化计数器
            int[,] 频次计数器 = new int[10, 29];
            for (int i = 0; i < 10; i++)
            {
                for (int j = 0; j < 29; j++)
                {
                    频次计数器[i, j] = 0;
                }
            }
            int currentHour = 0;
            if (isreal)
            {
                currentHour = DateTime.Now.Hour;
            }
            else
            {
                // ★★★ 关键修改：使用智能识别的分析基准小时，而不是系统当前小时 ★★★
                currentHour = GetAnalysisHour(数据采集对象);
            }


            foreach (var 数据项 in 数据采集对象.result.data)
            {
                string[] 数字字符串数组 = 数据项.preDrawCode.Split(',');
                DateTime drawTime = DateTime.ParseExact(数据项.preDrawTime, "yyyy-MM-dd HH:mm:ss", null);

                int drawHour = drawTime.Hour;
                int currentHourGroup = (drawTime.Minute * 60 + drawTime.Second) / (15 * 60);

                // ★★★ 关键修改：去重处理 ★★★
                HashSet<int> 唯一数字集合 = new HashSet<int>();
                foreach (string 数字字符串 in 数字字符串数组)
                {
                    int 数字 = int.Parse(数字字符串);
                    唯一数字集合.Add(数字);
                }

                foreach (int 数字 in 唯一数字集合)
                {
                    频次计数器[数字, drawTime.Hour]++;
                    频次计数器[数字, 24]++; // 统计总频次

                    if (drawHour == currentHour)
                    {
                        频次计数器[数字, 25 + currentHourGroup]++;
                    }
                }
            }

            // 将计数器的结果添加到DataTable
            for (int i = 0; i < 10; i++)
            {
                DataRow 新行 = 频次表.NewRow();
                新行["数字"] = i;
                新行[1] = 频次计数器[i,24];
                for (int j = 0; j < 24; j++)
                {
                    新行[j + 2] = 频次计数器[i, j];
                }

              


                频次表.Rows.Add(新行);
            }







            return (频次表);
        }


        public DataTable 统计频次含时段1(Shujucaiji 数据采集对象)
        {


            // 创建一个新的DataTable
            DataTable 频次表 = new DataTable();
            频次表.Columns.Add("数字", typeof(int));
            频次表.Columns.Add("总频次", typeof(int));
            for (int i = 0; i < 24; i++)
            {
                频次表.Columns.Add($"{i}时", typeof(int));
            }
            // 添加当前小时的4个分组列
            for (int i = 1; i <= 4; i++)
            {
                频次表.Columns.Add($"{i * 12}期", typeof(int));
            }
            // 添加当前小时的12个分组列
            for (int i = 1; i <= 8; i++)
            {
                频次表.Columns.Add($"新{i * 6}期", typeof(int));
            }




            // 初始化计数器
            int[,] 频次计数器 = new int[10, 37];
            for (int i = 0; i < 10; i++)
            {
                for (int j = 0; j < 37; j++)
                {
                    频次计数器[i, j] = 0;
                }
            }
            int currentHour = 0;
            if (isreal)
            {
                currentHour = DateTime.Now.Hour;
            }
            else
            {
                // ★★★ 关键修改：使用智能识别的分析基准小时，而不是系统当前小时 ★★★
                currentHour = GetAnalysisHour(数据采集对象);
            }


            // 遍历数据项
            foreach (var 数据项 in 数据采集对象.result.data)
            {
                // 解析preDrawCode的结构
                string[] 数字字符串数组 = 数据项.preDrawCode.Split(',');
                DateTime drawTime = DateTime.ParseExact(数据项.preDrawTime, "yyyy-MM-dd HH:mm:ss", null);

                int drawHour = drawTime.Hour;
                int currentHourGroup = (drawTime.Minute * 60 + drawTime.Second) / (15 * 60); // 计算当前小时的分组


                foreach (string 数字字符串 in 数字字符串数组)
                {
                    int 数字 = int.Parse(数字字符串);
                    频次计数器[数字, drawTime.Hour]++;
                    频次计数器[数字, 24]++; // 统计总频次

                    if (drawHour == currentHour) // 仅在当前小时增加分组频次
                    {
                        频次计数器[数字, 25 + currentHourGroup]++; // 统计当前小时的分组频次
                    }



                }
            }

            // 遍历数据项
            foreach (var 数据项 in 数据采集对象.result.data)
            {
                // 解析preDrawCode的结构
                string[] 数字字符串数组 = 数据项.preDrawCode.Split(',');
                DateTime drawTime = DateTime.ParseExact(数据项.preDrawTime, "yyyy-MM-dd HH:mm:ss", null);

                int drawHour = drawTime.Hour;
                int currentHourGroup = (drawTime.Minute * 60 + drawTime.Second) / (450); // 计算当前小时的分组


                foreach (string 数字字符串 in 数字字符串数组)
                {
                    int 数字 = int.Parse(数字字符串);
                    //  频次计数器[数字, drawTime.Hour]++;


                    if (drawHour == currentHour) // 仅在当前小时增加分组频次
                    {
                        频次计数器[数字, 29 + currentHourGroup]++; // 统计当前小时的分组频次
                    }



                }
            }





            // 将计数器的结果添加到DataTable
            for (int i = 0; i < 10; i++)
            {
                DataRow 新行 = 频次表.NewRow();
                新行["数字"] = i;
                新行[1] = 频次计数器[i, 24];
                for (int j = 0; j < 24; j++)
                {
                    新行[j + 2] = 频次计数器[i, j];
                }

                for (int j = 0; j < 12; j++)
                {
                    新行[j + 26] = 频次计数器[i, 25 + j]; // 添加当前小时的分组频次
                }


                频次表.Rows.Add(新行);
            }







            return (频次表);




        }



        public DataTable 统计频次1(Shujucaiji 数据采集对象)
        {
            // 创建一个新的DataTable
            DataTable 频次表 = new DataTable();
            频次表.Columns.Add("数字", typeof(int));
            频次表.Columns.Add("总频次", typeof(int));
            for (int i = 0; i < 24; i++)
            {
                频次表.Columns.Add($"{i}时", typeof(int));
            }
            // 添加当前小时的4个分组列
            for (int i = 1; i <= 4; i++)
            {
                频次表.Columns.Add($"{i * 12}期", typeof(int));
            }

            // 初始化计数器
            int[,] 频次计数器 = new int[10, 29];
            for (int i = 0; i < 10; i++)
            {
                for (int j = 0; j < 29; j++)
                {
                    频次计数器[i, j] = 0;
                }
            }
            int currentHour = 0;
            if (isreal)
            {
                currentHour = DateTime.Now.Hour;
            }
            else
            {
                // ★★★ 关键修改：使用智能识别的分析基准小时，而不是系统当前小时 ★★★
                currentHour = GetAnalysisHour(数据采集对象);
            }


            // 遍历数据项
            foreach (var 数据项 in 数据采集对象.result.data)
            {
                // 解析preDrawCode的结构
                string[] 数字字符串数组 = 数据项.preDrawCode.Split(',');
                DateTime drawTime = DateTime.ParseExact(数据项.preDrawTime, "yyyy-MM-dd HH:mm:ss", null);

                int drawHour = drawTime.Hour;
                int currentHourGroup = (drawTime.Minute * 60 + drawTime.Second) / (15 * 60); // 计算当前小时的分组


                foreach (string 数字字符串 in 数字字符串数组)
                {
                    int 数字 = int.Parse(数字字符串);
                    频次计数器[数字, drawTime.Hour]++;
                    频次计数器[数字, 24]++; // 统计总频次

                    if (drawHour == currentHour) // 仅在当前小时增加分组频次
                    {
                        频次计数器[数字, 25 + currentHourGroup]++; // 统计当前小时的分组频次
                    }



                }
            }

            // 将计数器的结果添加到DataTable
            for (int i = 0; i < 10; i++)
            {
                DataRow 新行 = 频次表.NewRow();
                新行["数字"] = i;
                新行[1] = 频次计数器[i, 24];
                for (int j = 0; j < 24; j++)
                {
                    新行[j + 2] = 频次计数器[i, j];
                }




                频次表.Rows.Add(新行);
            }







            return (频次表);
        }






        /// <summary>
        /// 修复版本2：简化版 - 直接修复映射错误
        /// </summary>
        public DataTable GetSortedTableByHour(DataTable sortedTable)
        {
            int currentHour = 0;
            if (isreal)
            {
                currentHour = DateTime.Now.Hour;
            }
            else
            {
                currentHour = GetCurrentAnalysisHour(sortedTable);
            }
            // 创建新的DataTable
            DataTable newTable = new DataTable();
            newTable.Columns.Add("总频次", typeof(int));
            newTable.Columns.Add("总频次数", typeof(int));
            newTable.Columns.Add("当前时", typeof(int));
            newTable.Columns.Add("当前频", typeof(int));

            // 添加当前小时的4个分组列
            for (int i = 1; i <= 4; i++)
            {
                newTable.Columns.Add($"{i * 12}期数", typeof(int));
                newTable.Columns.Add($"{i * 12}期频", typeof(int));
            }

            // 遍历排序表中的每一行
            foreach (DataRow row in sortedTable.Rows)
            {
                // 创建新的DataRow
                DataRow newRow = newTable.NewRow();

                // 将总频次和总频次数从排序表中复制到新表中
                newRow["总频次"] = row["总频次"];
                newRow["总频次数"] = row["总频次数"];

                // 将当前时段和当前时段数从排序表中复制到新表中
                newRow["当前时"] = row[$"{currentHour}时"];
                newRow["当前频"] = row[$"{currentHour}时数"];

                // ★★★ 关键修复：正确的数据映射 ★★★
                for (int i = 1; i <= 4; i++)
                {
                    string periodColumn = $"{i * 12}期";
                    string periodDataColumn = $"{i * 12}期数";

                    newRow[$"{i * 12}期数"] = row[periodColumn];        // 显示数字（0-9）
                    newRow[$"{i * 12}期频"] = row[periodDataColumn];    // 显示频次值（不是数字！）

                    // ★★★ 原来的错误代码：
                    // newRow[$"{i * 12}期频"] = row[$"{i * 12}期数"]; // 错误：这里显示的是数字，不是频次
                }

                // 将新的DataRow添加到新的DataTable中
                newTable.Rows.Add(newRow);
            }

            return newTable;
        }

        /// <summary>
        /// 简化修复版本：至少修复数据显示问题
        /// </summary>
        public DataTable GetSortedTableByHourSix(DataTable sortedTable)
        {
            // 创建新的DataTable
            DataTable newTable = new DataTable();

            // 添加当前小时的8个分组列（每6期一组）
            for (int i = 1; i <= 8; i++)
            {
                newTable.Columns.Add($"{i * 6}期数", typeof(int));
                newTable.Columns.Add($"{i * 6}期频", typeof(int));
            }

            // 遍历排序表中的每一行
            foreach (DataRow row in sortedTable.Rows)
            {
                // 创建新的DataRow
                DataRow newRow = newTable.NewRow();

                // ★★★ 检查映射是否正确 ★★★
                for (int i = 1; i <= 8; i++)
                {
                    string newPeriodColumn = $"新{i * 6}期";
                    string newPeriodDataColumn = $"新{i * 6}期数";

                    // 确保正确的数据映射
                    newRow[$"{i * 6}期数"] = row[newPeriodColumn];        // 显示数字（0-9）
                    newRow[$"{i * 6}期频"] = row[newPeriodDataColumn];    // 显示频次值

                    // ★★★ 原来的代码（检查是否有映射错误）：
                    // newRow[$"{i * 6}期数"] = row[$"新{i * 6}期"];     // 看起来是对的
                    // newRow[$"{i * 6}期频"] = row[$"新{i * 6}期数"];   // 看起来也是对的
                }

                // 将新的DataRow添加到新的DataTable中
                newTable.Rows.Add(newRow);
            }

            return newTable;
        }



        public void ClearFutureCellsBasedOnCurrentPeriod(DevExpress.XtraGrid.Views.BandedGrid.BandedGridView bandedGridView)
        {
            // 获取当前时间
            DateTime currentTime = DateTime.Now;

            // 计算当前小时内的总秒数，从30秒开始
            int totalSecondsInCurrentHour = currentTime.Minute * 60 + currentTime.Second - 30;

            // 每75秒一期
            int secondsPerPeriod = 75;

            // 计算当前开到第几期
            int currentPeriod = totalSecondsInCurrentHour / secondsPerPeriod + 1; // 加1是因为从30秒开始

            // 定义各 Band 对应的期数范围
            int[] bandPeriodRanges = { 0, 12, 24, 36, 48 };

            // 找到当前期数所在的范围
            int currentRangeIndex = 0;
            for (int i = 1; i < bandPeriodRanges.Length; i++)
            {
                if (bandPeriodRanges[i-1]<currentPeriod&& currentPeriod <= bandPeriodRanges[i])
                {
                    currentRangeIndex = i;
                    break;
                }
            }

            // 清除当前范围之后的 Band 下的所有单元格
            for (int i = currentRangeIndex + 2; i < bandedGridView.Bands.Count; i++)
            {
                foreach (DevExpress.XtraGrid.Views.BandedGrid.BandedGridColumn col in bandedGridView.Bands[i].Columns)
                {
                    for (int rowHandle = 0; rowHandle < bandedGridView.RowCount; rowHandle++)
                    {
                        bandedGridView.SetRowCellValue(rowHandle, col, "");
                    }
                }
            }
        }
        public void ClearFutureCellsBasedOnCurrentPeriodSix(DevExpress.XtraGrid.Views.BandedGrid.BandedGridView bandedGridView)
        {
            // 获取当前时间
            DateTime currentTime = DateTime.Now;

            // 计算当前小时内的总秒数，从30秒开始
            int totalSecondsInCurrentHour = currentTime.Minute * 60 + currentTime.Second - 30;

            // 每75秒一期
            int secondsPerPeriod = 75;

            // 计算当前开到第几期
            int currentPeriod = totalSecondsInCurrentHour / secondsPerPeriod + 1; // 加1是因为从30秒开始

            // 定义各 Band 对应的期数范围
            int[] bandPeriodRanges = { 0,6,12,18,24,30,36,42,48 };

            // 找到当前期数所在的范围
            int currentRangeIndex = 0;
            for (int i = 0; i < bandPeriodRanges.Length-1; i++)
            {
                if (bandPeriodRanges[i] < currentPeriod && currentPeriod <= bandPeriodRanges[i+1])
                {
                    currentRangeIndex = i;
                    break;
                }
            }

            // 清除当前范围之后的 Band 下的所有单元格
            for (int i = currentRangeIndex+1 ; i < bandedGridView.Bands.Count; i++)
            {
                foreach (DevExpress.XtraGrid.Views.BandedGrid.BandedGridColumn col in bandedGridView.Bands[i].Columns)
                {
                    for (int rowHandle = 0; rowHandle < bandedGridView.RowCount; rowHandle++)
                    {
                        bandedGridView.SetRowCellValue(rowHandle, col, "");
                    }
                }
            }
        }


        public void ClearFutureHourCells(DevExpress.XtraGrid.Views.BandedGrid.BandedGridView bandedGridView)
        {
            // 获取当前小时
            int currentHour = DateTime.Now.Hour;

            // 遍历每个 Band
            for (int i = 1; i < bandedGridView.Bands.Count; i++) // 从第二个 Band 开始，因为第一个 Band 的名字是 "总频次"
            {
                // 尝试从 Band 的名字中解析 hour
                int hour;
                if (int.TryParse(bandedGridView.Bands[i].Caption.Replace("时", ""), out hour) && hour > currentHour)

                {
                    // hour 大于当前小时，所以我们将该 Band 下的单元格值设置为空字符串
                    foreach (DevExpress.XtraGrid.Views.BandedGrid.BandedGridColumn col in bandedGridView.Bands[i].Columns)
                    {
                        for (int rowHandle = 0; rowHandle < bandedGridView.RowCount; rowHandle++)
                        {
                            bandedGridView.SetRowCellValue(rowHandle, col, "");
                        }
                    }
                }
            }
        }


        // ★★★ 修复2：创建空的但结构正确的DataTable ★★★
        private DataTable CreateEmptySortedTable()
        {
            DataTable emptyTable = new DataTable();

            // 添加基本列
            emptyTable.Columns.Add("总频次", typeof(int));
            emptyTable.Columns.Add("总频次数", typeof(int));

            // 添加小时列
            for (int i = 0; i < 24; i++)
            {
                emptyTable.Columns.Add($"{i}时", typeof(int));
                emptyTable.Columns.Add($"{i}时数", typeof(int));
            }

            // 添加期数列
            for (int i = 1; i <= 4; i++)
            {
                emptyTable.Columns.Add($"{i * 12}期", typeof(int));
                emptyTable.Columns.Add($"{i * 12}期数", typeof(int));
            }

            System.Diagnostics.Debug.WriteLine("创建了空的排序表结构");
            return emptyTable;
        }

        public DataTable 统计频次排序(DataTable 频次表)
        {

            // ★★★ 新增：检查输入参数是否有效 ★★★
            if (频次表 == null || 频次表.Rows.Count == 0 || 频次表.Columns.Count == 0)
            {
                System.Diagnostics.Debug.WriteLine("统计频次排序：输入的频次表为空或无效");
                // 返回一个空的但结构正确的DataTable
                return CreateEmptySortedTable();
            }


            // 创建新的DataTable
            DataTable 排序表 = new DataTable();
            for (int i = 1; i < 频次表.Columns.Count; i++)
            {
                排序表.Columns.Add(频次表.Columns[i].ColumnName, typeof(int));
                排序表.Columns.Add($"{频次表.Columns[i].ColumnName}数", typeof(int));
            }

           
              
                DataView dv1 = 频次表.DefaultView;
                dv1.Sort = $"总频次 DESC";
                频次表 = dv1.ToTable();
                for (int ir = 0; ir < 10; ir++)
                {
                    DataRow newRow = 排序表.NewRow();

                    newRow[0]=频次表.Rows[ir][0];
                    newRow[1]= 频次表.Rows[ir][1];
                排序表.Rows.Add(newRow);
            }
            // 遍历每一列，按照单元格值从大到小排序
           
            for (int col = 2; col < (38); col += 1)
            {
                DataView dv = 频次表.DefaultView;
                string columnName;
                if (col - 2 < 24) // 对于前24列，按照小时命名
                {
                    columnName = $"{(col - 2)}时";
                }
                else if (col - 2 < 28)
                {

                    columnName = $"{(col - 25) * 12}期";

                }
                else
                // 对于最后4列，使用期数命名
                {
                    columnName = $"新{(col - 29) * 6}期";
                }
                dv.Sort = $"{columnName} DESC";
                DataTable dtSorted = dv.ToTable();
                if(col==37)
                {
                    int m= 0;
                }
                // 遍历每一行，填充新的DataTable
                for (int row = 0; row < 频次表.Rows.Count; row++)
                {
                    排序表.Rows[row].BeginEdit();
                    排序表.Rows[row][(col)*2 - 2] = dtSorted.Rows[row][0];
                    排序表.Rows[row][(col) * 2 - 1] = dtSorted.Rows[row][col];
                    排序表.Rows[row].EndEdit();
                }
            }

            return 排序表;
        }
        public DataTable 统计频次排序Six(DataTable 频次表)
        {
            // 创建新的DataTable
            DataTable 排序表 = new DataTable();
            for (int i = 1; i < 频次表.Columns.Count; i++)
            {
                排序表.Columns.Add(频次表.Columns[i].ColumnName, typeof(int));
                排序表.Columns.Add($"{频次表.Columns[i].ColumnName}数", typeof(int));
            }



            DataView dv1 = 频次表.DefaultView;
            dv1.Sort = $"总频次 DESC";
            频次表 = dv1.ToTable();
            for (int ir = 0; ir < 10; ir++)
            {
                DataRow newRow = 排序表.NewRow();

                newRow[0] = 频次表.Rows[ir][0];
                newRow[1] = 频次表.Rows[ir][1];
                排序表.Rows.Add(newRow);
            }
            // 遍历每一列，按照单元格值从大到小排序

            for (int col = 2; col < (30); col += 1)
            {
                DataView dv = 频次表.DefaultView;
                string columnName;
                if (col - 2 < 24) // 对于前24列，按照小时命名
                {
                    columnName = $"{(col - 2)}时";
                }
                else // 对于最后4列，使用期数命名
                {
                    columnName = $"{(col - 25) * 12}期";
                }
                dv.Sort = $"{columnName} DESC";
                DataTable dtSorted = dv.ToTable();
                if (col == 29)
                {
                    int m = 0;
                }
                // 遍历每一行，填充新的DataTable
                for (int row = 0; row < 频次表.Rows.Count; row++)
                {
                    排序表.Rows[row].BeginEdit();
                    排序表.Rows[row][(col) * 2 - 2] = dtSorted.Rows[row][0];
                    排序表.Rows[row][(col) * 2 - 1] = dtSorted.Rows[row][col];
                    排序表.Rows[row].EndEdit();
                }
            }

            return 排序表;
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            UnifyAllGridViewStyles();

            dateTimePicker1.Format = DateTimePickerFormat.Short;
            // ★★★ 新增：初始化comboBoxEdithour ★★★
            comboBoxEdithour.Properties.Items.Clear();
            for (int i = 0; i <= 23; i++)
            {
                comboBoxEdithour.Properties.Items.Add($"{i}时");
            }
          
            comboBoxEdithour.EditValue = $"{DateTime.Now.Hour}时"; // 默认当前小时

            // comboBoxEdit1初始化为1-48期
            comboBoxEdit1.Properties.Items.Clear();
            comboBoxEdit1.Properties.Items.Add("全部");
            for (int i = 1; i <= 48; i++)
            {
                comboBoxEdit1.Properties.Items.Add($"{i}期");
            }
            comboBoxEdit1.EditValue = "全部"; // 默认选择全部

            // 初始化dateTimePicker1
            dateTimePicker1.Format = DateTimePickerFormat.Short;
            dateTimePicker1.Value = DateTime.Now.Date; // 默认今天


            GridBand band1 = new GridBand();
           band1.Caption = "总频次";

           // 创建子列1
           BandedGridColumn column1 = new BandedGridColumn();
           column1.Name = "总频次";
           column1.FieldName = "总频次";
           column1.Caption = "数";
           column1.Visible = true;
           band1.Columns.Add(column1);
           // this.bandedGridView.Columns.Add(column1);

         
            // 创建子列2

            BandedGridColumn column2 = new BandedGridColumn();
            column2.Name = "总频次";
            column2.FieldName = "总频次数";
            column2.Visible = true;
            column2.Caption = "频";
        
          // this.bandedGridView6.Columns.Add(column2);
           band1.Columns.Add(column2);
            // 将 band1 添加到 bandedGridView1 中
          //  bandedGridView6.Bands.Add(band1);

           // 循环遍历每两列为一个 band
           for (int i = 2; i < 50; i += 2)
           {
               // 创建一个新的 band
               GridBand band = new GridBand();
               int hour = (i - 2) / 2 ;
               band.Caption = $"{hour}时";

               // 创建子列1
               BandedGridColumn column3 = new BandedGridColumn();
               column3.FieldName = band.Caption;
               column3.Name = band.Caption + "数";
               column3.Caption = "数";
               column3.Visible = true;
               column3.AppearanceHeader.BackColor = band.AppearanceHeader.BackColor; // 设置列的背景色
               column3.AppearanceCell.BackColor = band.AppearanceHeader.BackColor; // 设置列中单元格的背景色
               // this.bandedGridView6.Columns.Add(column3);
                band.Columns.Add(column3);

               // 创建子列2
               BandedGridColumn column4 = new BandedGridColumn();
               column4.Name = band.Caption + "数据";
                column4.FieldName = $"{band.Caption}数";
               column4.Caption = "频";
               column4.Visible = true;
               column4.AppearanceHeader.BackColor = band.AppearanceHeader.BackColor; // 设置列的背景色
               column4.AppearanceCell.BackColor = band.AppearanceHeader.BackColor; // 设置列中单元格的背景色
               // this.bandedGridView6.Columns.Add(column4);
                band.Columns.Add(column4);


               


                // 将 band 添加到 bandedGridView1 中
               // bandedGridView6.Bands.Add(band);
           }
           


            timer1.Start();
           // loadsj();
            requesttosqlite();
        }








        // 添加这个新方法
        private void UnifyAllGridViewStyles()
        {
            // 统一所有BandedGridView的样式，以gridControl3为标准
            ConfigureGridViewStyle(this.bandedGridView3);  // gridControl4
            ConfigureGridViewStyle(this.bandedGridView4);  // gridControl5  
            ConfigureGridViewStyle(this.bandedGridView7);  // gridControl7
        }

        private void ConfigureGridViewStyle(DevExpress.XtraGrid.Views.BandedGrid.BandedGridView gridView)
        {
            // 与gridControl3(bandedGridView2)保持完全相同的样式
            gridView.OptionsBehavior.Editable = false;
            gridView.OptionsBehavior.ReadOnly = true;
            gridView.OptionsCustomization.AllowGroup = false;
            gridView.OptionsView.ShowGroupPanel = false;
            gridView.PaintStyleName = "UltraFlat";
            gridView.RowHeight = 10;

            // 清除可能存在的自定义字体设置
            gridView.Appearance.Row.Reset();
        }















        public void SetBandedGridViewColors(DevExpress.XtraGrid.Views.BandedGrid.BandedGridView bandedGridView)
        {
            // 颜色数组，用于交替 Band 的颜色
            Color[] colors = { Color.LightBlue, Color.LightCoral };

            // 遍历每个 Band
            for (int i = 0; i < bandedGridView.Bands.Count; i++)
            {
                // 为 Band 设置标题颜色
                // 为 Band 设置标题颜色
                bandedGridView.Bands[i].AppearanceHeader.BackColor = colors[i % colors.Length];
                bandedGridView.Bands[i].AppearanceHeader.Options.UseBackColor = true;
                bandedGridView.Bands[i].AppearanceHeader.BackColor2 = colors[i % colors.Length]; // 额外设置


                // 为 Band 中的每个列设置相同的颜色
                foreach (DevExpress.XtraGrid.Views.BandedGrid.BandedGridColumn col in bandedGridView.Bands[i].Columns)
                {
                    col.AppearanceCell.BackColor = colors[i % colors.Length];
                    col.AppearanceCell.Options.UseBackColor = true;
                }
            }

            this.gridBand2.AppearanceHeader.BackColor = Color.LightGreen;

            foreach (DevExpress.XtraGrid.Views.BandedGrid.BandedGridColumn col in this.gridBand2.Columns)
            {
                col.AppearanceCell.BackColor = Color.LightGreen;
                col.AppearanceCell.Options.UseBackColor = true;
            }

        }

        private void timer1_Tick(object sender, EventArgs e)
        {

            // ★★★ 检查BackgroundWorker是否正在工作 ★★★
            if (!backgroundWorker1.IsBusy)
            {
                backgroundWorker1.RunWorkerAsync();
            }

            if (!backgroundWorker2.IsBusy)
            {
                backgroundWorker2.RunWorkerAsync();
            }

        }
        private  DataTable GetTodaysData()
        {
          
            string todaysDate = DateTime.Now.ToString("yyyy-MM-dd");
            string selectTodaysDataQuery = $"SELECT * FROM lottery_data WHERE preDrawDay = '{todaysDate}';";

            using (SQLiteConnection connection = new SQLiteConnection(this.connectionString))
            {
                connection.Open();
                SQLiteCommand cmd = new SQLiteCommand(selectTodaysDataQuery, connection);
                SQLiteDataAdapter adapter = new SQLiteDataAdapter(cmd);
                DataTable dataTable = new DataTable();
                adapter.Fill(dataTable);
                return dataTable;
            }
        }

        private void loadsj()
        {

            twodt dttwo = new twodt();


            #region dictionary生肖字典表
            Dictionary<int, string> dictsx = new Dictionary<int, string>();
            string[] animals = { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9" };

            for (int i = 0; i <= 9; i++)
            {
                dictsx.Add(i, animals[(i) % 12]);
            }
            #endregion

            #region dictionary生肖大小表

            Dictionary<int, string> dictds = new Dictionary<int, string>();
            for (int i = 0; i <= 49; i++)
            {
                string value = i % 2 == 0 ? "双" : "单";
                dictds.Add(i, value);
            }


            #endregion

            #region dictionary 生肖单双

            Dictionary<int, string> dictdx = new Dictionary<int, string>();
            for (int i = 0; i <= 49; i++)
            {
                string value = i > 4 ? "大" : "小";
                dictdx.Add(i, value);
            }

            #endregion

            #region 采集数据
            HttpHelper helper = new HttpHelper();
            HttpItem item1 = new HttpItem()
            {
                URL = "https://1689635.com/api/CQShiCai/getBaseCQShiCaiList.do?lotCode=10036",
            ProxyIp = "127.0.0.1:10809",
                UserAgent = @"Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/102.0.0.0 Safari/537.36",
                Accept = "text/html,application/xhtml+xml,application/xml;q=0.9,image/avif,image/webp,image/apng,*/*;q=0.8,application/signed-exchange;v=b3;q=0.9",
               
                AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
                Expect100Continue = false,

            };

            item1.Header.Add("Accept-Encoding: gzip, deflate, br");
            HttpResult res = helper.GetHtml(item1);

            string html = res.Html;

            #endregion


            Shujucaiji objjson = (Shujucaiji)HttpHelper.JsonToObject<Shujucaiji>(html);

            DataTable dt = new DataTable();
            dt.Columns.Add("preDrawIssue");
            dt.Columns.Add("preDrawCode");

            dt.Columns.Add("preDrawTime");//格式2023-04-05 23:00:30
            dt.Columns.Add("0");
            dt.Columns.Add("1");
            dt.Columns.Add("2");
            dt.Columns.Add("3");
            dt.Columns.Add("4");
            dt.Columns.Add("5");
            dt.Columns.Add("6");
            dt.Columns.Add("7");
            dt.Columns.Add("8");
            dt.Columns.Add("9");



            foreach (Datum tume in objjson.result.data)
            {
                // 2.创建一个datatable，将上面的issue,preDrawCode,preDrawTime存入到dt.

                DataRow dr = dt.NewRow();
                for (int i = 3; i < 13; i++)
                {
                    dr[i] = "1";
                }
                dr["preDrawIssue"] = tume.preDrawIssue;
                dr["preDrawCode"] = tume.preDrawCode;

                dr["preDrawTime"] = tume.preDrawTime;

                string preDrawCode = dr["preDrawCode"].ToString();

                List<string> zodiacsList = new List<string>();
                // 创建一个空字符串变量，用于存储生肖字符串
                string zodiacs = "";

                // 将 preDrawCode 字符串按逗号分割成一个整数数组
                string[] preDrawCodes = preDrawCode.Split(',');
                int[] numbers = Array.ConvertAll(preDrawCodes, int.Parse);

                // 遍历整数数组，将每个数对应的生肖加入到 zodiacs 字符串中
                foreach (int number in numbers)
                {
                    string zodiac = dictsx[number];
                    if (!zodiacsList.Contains(zodiac))
                    {
                        zodiacsList.Add(zodiac);
                    }
                }

          


                foreach (string zodiac in zodiacsList)
                {
                    int columnIndex = dt.Columns.IndexOf(zodiac);
                    if (columnIndex >= 0)
                    {
                        dr[columnIndex] = "-9";
                    }
                    else
                    {
                        // Console.WriteLine("未找到列：" + zodiac);
                    }
                }

                dt.Rows.Add(dr);
            }

            //dt按照issue从小到大排序

            DataView dv = dt.DefaultView;
            dv.Sort = "preDrawIssue";
            dt = dv.ToTable();

            // 创建一个新的DataTable，用于保存分析结果
            DataTable dtfx = dt.Copy();

            // 遍历dtfx中每个单元格
            for (int row = 0; row < dtfx.Rows.Count; row++)
            {
                for (int col = 3; col < 13; col++)
                {
                    // 如果单元格的值为1，说明这个生肖在当前行没有出现过
                    if (dtfx.Rows[row][col].ToString() == "1")
                    {
                        // 获取前一行相同列的单元格的值
                        int prevValue = 0;
                        if (row > 0)
                        {
                            prevValue = int.Parse(dtfx.Rows[row - 1][col].ToString());
                        }

                        // 如果前一行的值大于0，说明这个生肖上一行也没出现过，直接将值加1
                        if (prevValue > 0)
                        {
                            dtfx.Rows[row][col] = (prevValue) + 1;
                        }
                        // 如果前一行的值等于0，说明这个生肖上一行出现了，将当前值设为1
                        else
                        {
                            dtfx.Rows[row][col] = 1;
                        }
                    }
                }
            }

            DataView dv1 = dtfx.DefaultView;
            dv1.Sort = "preDrawIssue desc";

            dttwo.dttj = 统计频次(objjson);
            dttwo.dt1 = dv1.ToTable();
            DataTable dtpc = 统计频次排序(统计频次含时段(objjson));
        
        }
        /// <summary>
        /// 为实时模式设置alljson - 从当天0点到当前时间的完整数据
        /// </summary>
        /// <param name="realtimeData">实时数据对象</param>
        private void SetAllJsonForRealtimeMode(Shujucaiji realtimeData)
        {
            try
            {
                if (realtimeData?.result?.data == null || realtimeData.result.data.Count == 0)
                {
                    System.Diagnostics.Debug.WriteLine("实时数据为空，无法设置alljson");
                    return;
                }

                // 从实时数据中获取最新的时间点
                var latestData = realtimeData.result.data
                    .OrderByDescending(x =>
                    {
                        if (DateTime.TryParseExact(x.preDrawTime, "yyyy-MM-dd HH:mm:ss", null,
                            System.Globalization.DateTimeStyles.None, out DateTime time))
                            return time;
                        return DateTime.MinValue;
                    })
                    .FirstOrDefault();

                if (latestData == null)
                {
                    System.Diagnostics.Debug.WriteLine("无法获取最新数据项");
                    return;
                }

                if (DateTime.TryParseExact(latestData.preDrawTime, "yyyy-MM-dd HH:mm:ss", null,
                    System.Globalization.DateTimeStyles.None, out DateTime latestTime))
                {
                    // 获取当天从0点到最新时间的完整数据
                    DateTime targetDate = latestTime.Date;

                    // 获取当天完整数据
                    Shujucaiji fullDayData = GetDataByDate(targetDate);

                    if (fullDayData?.result?.data != null)
                    {
                        // 过滤从0点到最新时间的数据
                        var filteredData = fullDayData.result.data
                            .Where(x => !string.IsNullOrEmpty(x.preDrawTime))
                            .Where(x =>
                            {
                                try
                                {
                                    DateTime drawTime = DateTime.ParseExact(x.preDrawTime, "yyyy-MM-dd HH:mm:ss", null);
                                    return drawTime.Date == targetDate && drawTime <= latestTime;
                                }
                                catch { return false; }
                            })
                            .OrderBy(x => x.preDrawIssue)
                            .ToList();

                        // 设置alljson
                        alljson = new Shujucaiji();
                        alljson.result = new Result();
                        alljson.result.data = filteredData;

                        System.Diagnostics.Debug.WriteLine($"实时模式alljson设置完成: {targetDate:yyyy-MM-dd} 00:00:00 到 {latestTime:yyyy-MM-dd HH:mm:ss}");
                        System.Diagnostics.Debug.WriteLine($"实时模式alljson数据量: {filteredData.Count}条");
                    }
                    else
                    {
                        System.Diagnostics.Debug.WriteLine("无法获取当天完整数据，alljson设置失败");
                    }
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine("无法解析最新数据时间");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"设置实时模式alljson时发生错误: {ex.Message}");
            }
        }
        /// <summary>
        /// 新版本的GetObjJsonData方法 - 简化逻辑
        /// </summary>
        private Shujucaiji GetObjJsonData_New()
        {
            try
            {
                Shujucaiji objjson = null;

                // 根据当前模式获取数据
                if (_useFilteredData && _filteredDataSource != null)
                {
                    // 历史数据模式：直接使用已过滤的数据
                    objjson = _filteredDataSource;
                }
                else
                {
                    // 实时数据模式：获取实时数据
                    objjson = GetRealtimeData();

                    // 如果获取失败，返回null
                    if (objjson == null)
                    {
                        return null;
                    }
                    // ★★★ 新增：实时模式下也需要设置alljson ★★★
                    SetAllJsonForRealtimeMode(objjson);
                    // 对实时数据应用过滤（如果用户在UI中选择了特定条件）
                    // 注意：这里可以选择是否对实时数据也应用UI过滤条件
                    objjson = FilterDataByHourAndPeriod(objjson);
                }

                // 最终验证
                if (!ValidateFilteredData(objjson))
                {
                    return null;
                }

                return objjson;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"获取objjson数据失败: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// 修复版本：完全去重的频次统计方法
        /// </summary>
        public DataTable 统计频次含时段_完全去重版本(Shujucaiji 数据采集对象)
        {
        
            // 创建一个新的DataTable
            DataTable 频次表 = new DataTable();
            频次表.Columns.Add("数字", typeof(int));
            频次表.Columns.Add("总频次", typeof(int));
            for (int i = 0; i < 24; i++)
            {
                频次表.Columns.Add($"{i}时", typeof(int));
            }
            // 添加当前小时的4个分组列
            for (int i = 1; i <= 4; i++)
            {
                频次表.Columns.Add($"{i * 12}期", typeof(int));
            }
            // 添加当前小时的12个分组列
            for (int i = 1; i <= 8; i++)
            {
                频次表.Columns.Add($"新{i * 6}期", typeof(int));
            }

            // 初始化计数器
            int[,] 频次计数器 = new int[10, 37];
            for (int i = 0; i < 10; i++)
            {
                for (int j = 0; j < 37; j++)
                {
                    频次计数器[i, j] = 0;
                }
            }

            // ★★★ 修改：总频次使用全局变量alljson ★★★
            if (alljson?.result?.data != null)
            {
                foreach (var 数据项 in alljson.result.data)
                {
                    string[] 数字字符串数组 = 数据项.preDrawCode.Split(',');

                    // 对每期数据去重处理
                    HashSet<int> 唯一数字集合 = new HashSet<int>();
                    foreach (string 数字字符串 in 数字字符串数组)
                    {
                        int 数字 = int.Parse(数字字符串);
                        唯一数字集合.Add(数字);
                    }

                    // 累加到总频次
                    foreach (int 数字 in 唯一数字集合)
                    {
                        频次计数器[数字, 24]++; // 总频次
                    }
                }

                System.Diagnostics.Debug.WriteLine($"总频次计算完成，使用alljson数据{alljson.result.data.Count}条");
            }
            else
            {
                System.Diagnostics.Debug.WriteLine("alljson为空，总频次将为0");
            }

            int currentHour =0;
            if (isreal)
            {
                currentHour = DateTime.Now.Hour;
            }
            else
            {
                // ★★★ 关键修改：使用智能识别的分析基准小时，而不是系统当前小时 ★★★
                 currentHour = GetAnalysisHour(数据采集对象);
            }
         









            // ★★★ 修复：第一轮统计改为去重 ★★★
            foreach (var 数据项 in 数据采集对象.result.data)
            {
                string[] 数字字符串数组 = 数据项.preDrawCode.Split(',');
                DateTime drawTime = DateTime.ParseExact(数据项.preDrawTime, "yyyy-MM-dd HH:mm:ss", null);

                int drawHour = drawTime.Hour;
                int currentHourGroup = (drawTime.Minute * 60 + drawTime.Second) / (15 * 60);

                // ★★★ 关键修改：对每期数据去重处理 ★★★
                HashSet<int> 唯一数字集合 = new HashSet<int>();
                foreach (string 数字字符串 in 数字字符串数组)
                {
                    int 数字 = int.Parse(数字字符串);
                    唯一数字集合.Add(数字);
                }

                // 使用去重后的数字进行统计
                foreach (int 数字 in 唯一数字集合)
                {
                    频次计数器[数字, drawTime.Hour]++;  // ✅ 去重后的小时频次
                

                    if (drawHour == currentHour)
                    {
                        频次计数器[数字, 25 + currentHourGroup]++;  // ✅ 去重后的12期分组
                    }
                }
            }


            // 第二轮统计：6期分组（保持去重逻辑）
            foreach (var 数据项 in 数据采集对象.result.data)
            {
                string[] 数字字符串数组 = 数据项.preDrawCode.Split(',');
                DateTime drawTime = DateTime.ParseExact(数据项.preDrawTime, "yyyy-MM-dd HH:mm:ss", null);

                int drawHour = drawTime.Hour;
                int currentHourGroup = (drawTime.Minute * 60 + drawTime.Second) / (450);

                // 去重处理
                HashSet<int> 唯一数字集合 = new HashSet<int>();
                foreach (string 数字字符串 in 数字字符串数组)
                {
                    int 数字 = int.Parse(数字字符串);
                    唯一数字集合.Add(数字);
                }

                foreach (int 数字 in 唯一数字集合)
                {
                    if (drawHour == currentHour)
                    {
                        频次计数器[数字, 29 + currentHourGroup]++;  // 6期分组
                    }
                }
            }



            // 将计数器的结果添加到DataTable
            for (int i = 0; i < 10; i++)
            {
                DataRow 新行 = 频次表.NewRow();
                新行["数字"] = i;
                新行[1] = 频次计数器[i, 24]; // 总频次
                for (int j = 0; j < 24; j++)
                {
                    新行[j + 2] = 频次计数器[i, j]; // 各小时频次
                }

                for (int j = 0; j < 12; j++)
                {
                    新行[j + 26] = 频次计数器[i, 25 + j]; // 期数分组频次
                }

                频次表.Rows.Add(新行);
            }

            return 频次表;
        
        }

        /// <summary>
        /// 完全不去重的频次统计方法（原始逻辑）
        /// </summary>
        public DataTable 统计频次含时段_完全不去重版本(Shujucaiji 数据采集对象)
        {
            // 创建一个新的DataTable
            DataTable 频次表 = new DataTable();
            频次表.Columns.Add("数字", typeof(int));
            频次表.Columns.Add("总频次", typeof(int));
            for (int i = 0; i < 24; i++)
            {
                频次表.Columns.Add($"{i}时", typeof(int));
            }
            for (int i = 1; i <= 4; i++)
            {
                频次表.Columns.Add($"{i * 12}期", typeof(int));
            }
            for (int i = 1; i <= 8; i++)
            {
                频次表.Columns.Add($"新{i * 6}期", typeof(int));
            }

            // 初始化计数器
            int[,] 频次计数器 = new int[10, 37];
            for (int i = 0; i < 10; i++)
            {
                for (int j = 0; j < 37; j++)
                {
                    频次计数器[i, j] = 0;
                }
            }

            // ★★★ 总频次使用全局变量alljson（不去重） ★★★
            if (alljson?.result?.data != null)
            {
                foreach (var 数据项 in alljson.result.data)
                {
                    string[] 数字字符串数组 = 数据项.preDrawCode.Split(',');

                    // 不去重：每个数字都计算
                    foreach (string 数字字符串 in 数字字符串数组)
                    {
                        int 数字 = int.Parse(数字字符串);
                        频次计数器[数字, 24]++; // 总频次
                    }
                }
            }


            int currentHour = 0;
            if (isreal)
            {
                currentHour = DateTime.Now.Hour;
            }
            else
            {
                // ★★★ 关键修改：使用智能识别的分析基准小时，而不是系统当前小时 ★★★
                currentHour = GetAnalysisHour(数据采集对象);
            }

            // ★★★ 第一轮：完全不去重统计 ★★★
            foreach (var 数据项 in 数据采集对象.result.data)
            {
                string[] 数字字符串数组 = 数据项.preDrawCode.Split(',');
                DateTime drawTime = DateTime.ParseExact(数据项.preDrawTime, "yyyy-MM-dd HH:mm:ss", null);

                int drawHour = drawTime.Hour;
                int currentHourGroup = (drawTime.Minute * 60 + drawTime.Second) / (15 * 60);

                // 不去重：每个数字都计算
                foreach (string 数字字符串 in 数字字符串数组)
                {
                    int 数字 = int.Parse(数字字符串);
                    频次计数器[数字, drawTime.Hour]++;
                 

                    if (drawHour == currentHour)
                    {
                        频次计数器[数字, 25 + currentHourGroup]++;
                    }
                }
            }

            // 第二轮：6期分组也不去重
            foreach (var 数据项 in 数据采集对象.result.data)
            {
                string[] 数字字符串数组 = 数据项.preDrawCode.Split(',');
                DateTime drawTime = DateTime.ParseExact(数据项.preDrawTime, "yyyy-MM-dd HH:mm:ss", null);

                int drawHour = drawTime.Hour;
                int currentHourGroup = (drawTime.Minute * 60 + drawTime.Second) / (450);

                foreach (string 数字字符串 in 数字字符串数组)
                {
                    int 数字 = int.Parse(数字字符串);

                    if (drawHour == currentHour)
                    {
                        频次计数器[数字, 29 + currentHourGroup]++;
                    }
                }
            }

            // 将结果添加到DataTable
            for (int i = 0; i < 10; i++)
            {
                DataRow 新行 = 频次表.NewRow();
                新行["数字"] = i;
                新行[1] = 频次计数器[i, 24];
                for (int j = 0; j < 24; j++)
                {
                    新行[j + 2] = 频次计数器[i, j];
                }

                for (int j = 0; j < 12; j++)
                {
                    新行[j + 26] = 频次计数器[i, 25 + j];
                }

                频次表.Rows.Add(新行);
            }

            return 频次表;
        }


        private void backgroundWorker1_DoWork(object sender, DoWorkEventArgs e)
        {
            twodt dttwo=new twodt();


            #region dictionary生肖字典表
            Dictionary<int, string> dictsx = new Dictionary<int, string>();
            string[] animals = { "0","1", "2", "3", "4", "5", "6", "7", "8", "9" };

            for (int i = 0; i <= 9; i++)
            {
                dictsx.Add(i, animals[(i ) % 12]);
            }
            #endregion

            #region dictionary生肖大小表

            Dictionary<int, string> dictds = new Dictionary<int, string>();
            for (int i = 0; i <= 49; i++)
            {
                string value = i % 2 == 0 ? "双" : "单";
                dictds.Add(i, value);
            }


            #endregion

            #region dictionary 生肖单双

            Dictionary<int, string> dictdx = new Dictionary<int, string>();
            for (int i = 0; i <= 49; i++)
            {
                string value = i > 4 ? "大" : "小";
                dictdx.Add(i, value);
            }

            #endregion

       
              // 获取过滤后的数据
    Shujucaiji objjson = GetObjJsonData_New();
    if (objjson == null)
    {
        e.Result = new twodt();
        return;
    }

  
            DataTable dt = new DataTable();
            dt.Columns.Add("preDrawIssue");
            dt.Columns.Add("preDrawCode");

            dt.Columns.Add("preDrawTime");//格式2023-04-05 23:00:30
            dt.Columns.Add("0");
            dt.Columns.Add("1");
            dt.Columns.Add("2");
            dt.Columns.Add("3");
            dt.Columns.Add("4");
            dt.Columns.Add("5");
            dt.Columns.Add("6");
            dt.Columns.Add("7");
            dt.Columns.Add("8");
            dt.Columns.Add("9");




            foreach (Datum tume in objjson.result.data)
            {
                // 2.创建一个datatable，将上面的issue,preDrawCode,preDrawTime存入到dt.
                
                DataRow dr = dt.NewRow();
                for (int i =3; i < 13; i++)
                {
                    dr[i] = "1";
                }
                dr["preDrawIssue"] =tume.preDrawIssue;
                dr["preDrawCode"] = tume.preDrawCode;

                dr["preDrawTime"] = tume.preDrawTime;
                
                string preDrawCode = dr["preDrawCode"].ToString();

                List<string> zodiacsList = new List<string>();
                // 创建一个空字符串变量，用于存储生肖字符串
                string zodiacs = "";

                // 将 preDrawCode 字符串按逗号分割成一个整数数组
                string[] preDrawCodes = preDrawCode.Split(',');
                int[] numbers = Array.ConvertAll(preDrawCodes, int.Parse);

                // 遍历整数数组，将每个数对应的生肖加入到 zodiacs 字符串中
                foreach (int number in numbers)
                {
                    string zodiac = dictsx[number];
                    if (!zodiacsList.Contains(zodiac))
                    {
                        zodiacsList.Add(zodiac);
                    }
                }

          

              
                foreach (string zodiac in zodiacsList)
                {
                    int columnIndex = dt.Columns.IndexOf(zodiac);
                    if (columnIndex >= 0)
                    {
                        dr[columnIndex] = "-9";
                    }
                    else
                    {
                        // Console.WriteLine("未找到列：" + zodiac);
                    }
                }
          
                dt.Rows.Add(dr);
            }

            //dt按照issue从小到大排序

            DataView dv = dt.DefaultView;
            dv.Sort = "preDrawIssue";
            dt = dv.ToTable();

            // 创建一个新的DataTable，用于保存分析结果
            DataTable dtfx = dt.Copy();

            // 遍历dtfx中每个单元格
            for (int row = 0; row < dtfx.Rows.Count; row++)
            {
                for (int col = 3; col < 13; col++)
                {
                    // 如果单元格的值为1，说明这个生肖在当前行没有出现过
                    if (dtfx.Rows[row][col].ToString() == "1")
                    {
                        // 获取前一行相同列的单元格的值
                        int prevValue = 0;
                        if (row > 0)
                        {
                            prevValue = int.Parse(dtfx.Rows[row - 1][col].ToString());
                        }

                        // 如果前一行的值大于0，说明这个生肖上一行也没出现过，直接将值加1
                        if (prevValue > 0)
                        {
                            dtfx.Rows[row][col] = (prevValue)+ 1;
                        }
                        // 如果前一行的值等于0，说明这个生肖上一行出现了，将当前值设为1
                        else
                        {
                            dtfx.Rows[row][col] = 1;
                        }
                    }
                }
            }

            DataView dv1 = dtfx.DefaultView;
            dv1.Sort = "preDrawIssue desc";






            dttwo.dttj = 统计频次(objjson);
           

            dttwo.dttj1 =统计频次1(objjson);
          
            dttwo.dttjsd = 统计频次含时段_完全去重版本(objjson);     // 显示5
            dttwo.dttjsd2 = 统计频次含时段_完全不去重版本(objjson);   // 显示6

            dttwo.dt1 = dv1.ToTable();

            e.Result = dttwo;
         



        }

        private void backgroundWorker1_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
        {
            twodt dttwo = e.Result as twodt;
            this._twodt = e.Result as twodt;

            // ★★★ 简化：根据数据模式处理gridControl1 ★★★
            if (_useFilteredData)
            {
                // 历史数据模式：直接显示所有数据（期数过滤已在加载时处理）
                gridView1.GridControl.DataSource = dttwo.dt1;
            }
            else
            {
                // 实时数据模式：根据comboBoxEdit1的选择过滤显示
                string selectedValue = comboBoxEdit1.EditValue.ToString();

                if (selectedValue == "全部")
                {
                    gridView1.GridControl.DataSource = dttwo.dt1;
                }
                else
                {
                    int showRows = int.Parse(selectedValue.Replace("期", ""));
                    DataTable filteredDataTable = dttwo.dt1.Clone();

                    for (int i = 0; i < Math.Min(showRows, dttwo.dt1.Rows.Count); i++)
                    {
                        filteredDataTable.ImportRow(dttwo.dt1.Rows[i]);
                    }

                    gridView1.GridControl.DataSource = filteredDataTable;
                }
            }

            // 更新其他GridControl（统计分析结果）
            this.gridView1.BestFitColumns();

            DataTable 排序表 = 统计频次排序(dttwo.dttjsd);

            DataTable 排序表2= 统计频次排序(dttwo.dttjsd2);
            //  this.gridControl6.DataSource = 排序表;

            this.gridControl3.DataSource = this.GetSortedTableByHour(排序表);
            this.gridControl4.DataSource = this.GetSortedTableByHourSix(排序表);

            this.gridControl7.DataSource = this.GetSortedTableByHourWithDuplicates(排序表2); // 不去重：显示更多差异
            this.gridControl5.DataSource = this.GetSortedTableByHourSix(排序表2);


            if(isreal)
            {


                this.ClearFutureCellsBasedOnCurrentPeriod(this.bandedGridView2);
                 this.ClearFutureCellsBasedOnCurrentPeriodSix(this.bandedGridView3);
                 this.ClearFutureCellsBasedOnCurrentPeriod(this.bandedGridView7);
                this.ClearFutureCellsBasedOnCurrentPeriodSix(this.bandedGridView4);

            }
            else
            {
                // 获取用户选择的期数
                int selectedPeriods = GetSelectedPeriodFromUI();
                // 为不同的网格使用专门的清除函数
                this.ClearFutureCellsFor12PeriodGrid(this.bandedGridView2, selectedPeriods);   // gridControl3
                this.ClearFutureCellsFor6PeriodGrid(this.bandedGridView3, selectedPeriods);    // gridControl4  
                this.ClearFutureCellsFor12PeriodGrid(this.bandedGridView7, selectedPeriods);   // gridControl7
                this.ClearFutureCellsFor6PeriodGrid(this.bandedGridView4, selectedPeriods);    // gridControl5

            }

          

        }

        private void gridView1_CustomColumnDisplayText(object sender, DevExpress.XtraGrid.Views.Base.CustomColumnDisplayTextEventArgs e)
        {

            if (e.Value == "-9")
            {
                e.DisplayText = "";
            }

            if (e.Value == "-8")
            {
                e.DisplayText = "";
            }
            
        }

        private void gridView1_RowCellStyle(object sender, DevExpress.XtraGrid.Views.Grid.RowCellStyleEventArgs e)
        {

            if (e.CellValue == "-9")
            {
                e.Appearance.BackColor = Color.OrangeRed;
            }

            if (e.CellValue == "-8")
            {
                e.Appearance.BackColor = Color.CadetBlue;
            }

        }

        private string requesttosqlite()
        {
            try
            {
                HttpHelper helper = new HttpHelper();
                HttpItem item1 = new HttpItem()
                {
                    URL = "https://1689635.com/api/CQShiCai/getBaseCQShiCai.do?lotCode=10036",
              ProxyIp = "127.0.0.1:10809",
                    UserAgent = @"Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/102.0.0.0 Safari/537.36",
                    Accept = "text/html,application/xhtml+xml,application/xml;q=0.9,image/avif,image/webp,image/apng,*/*;q=0.8,application/signed-exchange;v=b3;q=0.9",
                    AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
                    Expect100Continue = false,

                };

                item1.Header.Add("Accept-Encoding: gzip, deflate, br");
                HttpResult res = helper.GetHtml(item1);

                // 1. 解析JSON字符串
                JObject jsonObject = JObject.Parse(res.Html);
                JObject data = (JObject)jsonObject["result"]["data"];

                // 2. 从解析后的JSON对象中提取相关数据
                int preDrawIssue = (int)data["preDrawIssue"];
                string preDrawCode = (string)data["preDrawCode"];
                string preDrawTime = (string)data["preDrawTime"];
                string preDrawDate = (string)data["preDrawDate"];
                DateTime preDrawDateTime = DateTime.Parse(preDrawDate);
                string preDrawDay = preDrawDateTime.ToString("yyyy-MM-dd");

                // 3. 使用SQLiteHelper类中的ExecuteNonQuery方法将数据插入到lottery_data表中

              //  string insertDataQuery = "INSERT INTO lottery_data (preDrawIssue, preDrawCode, preDrawTime, preDrawDay) VALUES ('" + preDrawIssue + "',' " + preDrawCode + "', '" + preDrawTime + "', '" + preDrawDay + "');";

              //  SQLiteHelper.ExecuteNonQuery(connectionString, insertDataQuery, CommandType.Text);
                //SQLiteHelper.ExecuteNonQuery(connectionString, cmd);
                return preDrawCode;
            }
            catch (Exception e)
            {
                return "网络故障";
            }

            




        }
        private void backgroundWorker2_DoWork(object sender, DoWorkEventArgs e)
        {


           e.Result= requesttosqlite();

        }

        private void backgroundWorker2_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
        {
            this.labelControl2.Text = e.Result as string;



        }

        private void gridView2_CustomColumnDisplayText(object sender, DevExpress.XtraGrid.Views.Base.CustomColumnDisplayTextEventArgs e)
        {
            if (e.Value == "-9")
            {
                e.DisplayText = "";
            }

            if (e.Value == "-8")
            {
                e.DisplayText = "";
            }
        }

        private void gridView2_RowCellStyle(object sender, DevExpress.XtraGrid.Views.Grid.RowCellStyleEventArgs e)
        {
            if (e.CellValue == "-9")
            {
                e.Appearance.BackColor = Color.OrangeRed;
            }

            if (e.CellValue == "-8")
            {
                e.Appearance.BackColor = Color.CadetBlue;
            }

        }

        private void gridView2_CustomDrawCell(object sender, DevExpress.XtraGrid.Views.Base.RowCellCustomDrawEventArgs e)
        {
            if (e.Column.VisibleIndex % 2 == 0) // 偶数列
            {
                e.Appearance.BackColor = Color.LightBlue;
            }
            else // 奇数列
            {
                e.Appearance.BackColor = Color.LightPink;
            }


           



        }

        private void bandedGridView1_CustomDrawCell(object sender, DevExpress.XtraGrid.Views.Base.RowCellCustomDrawEventArgs e)
        {
            // 判断是否为数据行，且当前列不为第1列和第2列
            if (e.RowHandle >= 0 && e.Column.VisibleIndex >= 2)
            {
                BandedGridColumn k= e.Column as BandedGridColumn;
                GridBand band = k.OwnerBand;
                // 获取当前列所在的band
              

                // 设置当前列的背景色为所在band的背景色
                if (band != null)
                {
                    e.Appearance.BackColor = band.AppearanceHeader.BackColor;
                }
            }
        }

        private void gridView1_CustomDrawCell(object sender, DevExpress.XtraGrid.Views.Base.RowCellCustomDrawEventArgs e)
        {

            // 定义需要改变颜色的时间点
            List<string> lBlue = new List<string> { "06:45", "21:45", "36:45", "51:45" };
            List<string> lRed = new List<string> { "14:15", "29:15", "44:15", "59:15" };

            if (e.Column.Name == "colpreDrawTime")  // 检查列名称
            {
                DateTime dateTimeValue;

                if (DateTime.TryParse(e.CellValue?.ToString(), out dateTimeValue))  // 尝试解析时间
                {
                    string cellTime = dateTimeValue.ToString("mm:ss");  // 转换为 mm:ss 格式

                    // 检查时间点是否在列表中，并设置相应的背景颜色
                    if (lRed.Contains(cellTime))
                    {
                        e.Appearance.BackColor = Color.Red;
                    }
                    else if (lBlue.Contains(cellTime))
                    {
                        e.Appearance.BackColor = Color.LightSkyBlue;
                    }
                }
            }


        }

        private void listBox1_SelectedIndexChanged(object sender, EventArgs e)
        {






        }




        private void comboBoxEdit1_EditValueChanged(object sender, EventArgs e)
        {



        }
        /// <summary>
        /// 智能识别当前分析的小时
        /// </summary>
        /// <param name="sortedTable">排序后的统计表</param>
        /// <returns>当前分析小时（0-23）</returns>
        private int GetCurrentAnalysisHour(DataTable sortedTable)
        {
            try
            {
                // ★★★ 方案1：实时模式使用系统当前小时 ★★★
                if (isreal)
                {
                    int systemHour = DateTime.Now.Hour;
                    System.Diagnostics.Debug.WriteLine($"实时模式，使用系统当前小时: {systemHour}时");
                    return systemHour;
                }

                // ★★★ 方案2：历史模式优先从UI控件获取用户选择 ★★★
                try
                {
                    string selectedHour = comboBoxEdithour.EditValue?.ToString();
                    if (!string.IsNullOrEmpty(selectedHour))
                    {
                        int uiHour = int.Parse(selectedHour.Replace("时", ""));
                        if (uiHour >= 0 && uiHour <= 23)
                        {
                            System.Diagnostics.Debug.WriteLine($"从UI控件获取分析小时: {uiHour}时");
                            return uiHour;
                        }
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"从UI获取小时失败: {ex.Message}");
                }

                // ★★★ 方案3：从统计表中智能识别有数据的小时 ★★★
                if (sortedTable != null && sortedTable.Rows.Count > 0)
                {
                    // 检查表结构是否正确
                    if (!sortedTable.Columns.Contains("总频次") || !sortedTable.Columns.Contains("总频次数"))
                    {
                        System.Diagnostics.Debug.WriteLine("统计表结构异常，无法从中识别小时");
                        return DateTime.Now.Hour;
                    }

                    DataRow firstRow = sortedTable.Rows[0];

                    // 方法3a: 查找频次最高的小时（推荐）
                    int maxFrequency = 0;
                    int bestHour = DateTime.Now.Hour;

                    for (int hour = 0; hour < 24; hour++)
                    {
                        string hourDataColumn = $"{hour}时数";
                        if (sortedTable.Columns.Contains(hourDataColumn))
                        {
                            try
                            {
                                var value = firstRow[hourDataColumn];
                                if (value != null && value != DBNull.Value)
                                {
                                    int frequency = Convert.ToInt32(value);
                                    if (frequency > maxFrequency)
                                    {
                                        maxFrequency = frequency;
                                        bestHour = hour;
                                    }
                                }
                            }
                            catch (Exception ex)
                            {
                                System.Diagnostics.Debug.WriteLine($"解析{hour}时数据失败: {ex.Message}");
                            }
                        }
                    }

                    if (maxFrequency > 0)
                    {
                        System.Diagnostics.Debug.WriteLine($"从统计表识别分析小时: {bestHour}时 (最高频次: {maxFrequency})");
                        return bestHour;
                    }

                    // 方法3b: 查找第一个有数据的小时（备用方案）
                    for (int hour = 0; hour < 24; hour++)
                    {
                        string hourDataColumn = $"{hour}时数";
                        if (sortedTable.Columns.Contains(hourDataColumn))
                        {
                            try
                            {
                                var value = firstRow[hourDataColumn];
                                if (value != null && value != DBNull.Value && Convert.ToInt32(value) > 0)
                                {
                                    System.Diagnostics.Debug.WriteLine($"从统计表找到第一个有效小时: {hour}时");
                                    return hour;
                                }
                            }
                            catch (Exception ex)
                            {
                                System.Diagnostics.Debug.WriteLine($"解析{hour}时数据失败: {ex.Message}");
                            }
                        }
                    }
                }

                // ★★★ 方案4：从全局数据源_filteredDataSource获取 ★★★
                if (_filteredDataSource?.result?.data != null && _filteredDataSource.result.data.Count > 0)
                {
                    try
                    {
                        var firstData = _filteredDataSource.result.data.First();
                        if (!string.IsNullOrEmpty(firstData.preDrawTime))
                        {
                            if (DateTime.TryParseExact(firstData.preDrawTime, "yyyy-MM-dd HH:mm:ss", null,
                                System.Globalization.DateTimeStyles.None, out DateTime drawTime))
                            {
                                int dataHour = drawTime.Hour;
                                System.Diagnostics.Debug.WriteLine($"从过滤数据源获取分析小时: {dataHour}时");
                                return dataHour;
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"从过滤数据源获取小时失败: {ex.Message}");
                    }
                }

                // ★★★ 最终备用方案：使用系统当前小时 ★★★
                int fallbackHour = DateTime.Now.Hour;
                System.Diagnostics.Debug.WriteLine($"所有方案失败，使用系统当前小时: {fallbackHour}时");
                return fallbackHour;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"GetCurrentAnalysisHour异常: {ex.Message}");
                return DateTime.Now.Hour;
            }
        }
        /// <summary>
        /// 专门用于显示去重统计结果的方法
        /// </summary>
        public DataTable GetSortedTableByHourWithDuplicates(DataTable sortedTable)
        {
            int currentHour = 0;
            if (isreal)
            {
                 currentHour = DateTime.Now.Hour;
            }
            else
            {
                currentHour = GetCurrentAnalysisHour(sortedTable);
            }
           

            DataTable newTable = new DataTable();
            newTable.Columns.Add("总频次", typeof(int));
            newTable.Columns.Add("总频次数", typeof(int));
            newTable.Columns.Add("当前时", typeof(int));
            newTable.Columns.Add("当前频", typeof(int));

            // ★★★ 重点显示第二轮统计的差异 ★★★
            for (int i = 1; i <= 4; i++)
            {
                newTable.Columns.Add($"{i * 12}期数", typeof(int));
                newTable.Columns.Add($"{i * 12}期频", typeof(int));
            }

            // ★★★ 新增：显示6期分组的差异 ★★★
            for (int i = 1; i <= 8; i++)
            {
                newTable.Columns.Add($"6期{i}数", typeof(int));
                newTable.Columns.Add($"6期{i}频", typeof(int));
            }

            foreach (DataRow row in sortedTable.Rows)
            {
                DataRow newRow = newTable.NewRow();

                newRow["总频次"] = row["总频次"];
                newRow["总频次数"] = row["总频次数"];
                newRow["当前时"] = row[$"{currentHour}时"];
                newRow["当前频"] = row[$"{currentHour}时数"];

                // 12期分组
                for (int i = 1; i <= 4; i++)
                {
                    newRow[$"{i * 12}期数"] = row[$"{i * 12}期"];
                    newRow[$"{i * 12}期频"] = row[$"{i * 12}期数"];    // ✅ 修复：获取频次值
                }

                for (int i = 1; i <= 8; i++)
                {
                    newRow[$"6期{i}数"] = row[$"新{i * 6}期"];
                    newRow[$"6期{i}频"] = row[$"新{i * 6}期数"];       // ✅ 修复：获取频次值
                }

                newTable.Rows.Add(newRow);
            }

            return newTable;
        }


        /// <summary>
        /// 验证过滤后的数据是否有效
        /// </summary>
        /// <param name="filteredData">过滤后的数据</param>
        /// <returns>验证结果</returns>
        private bool ValidateFilteredData(Shujucaiji filteredData)
        {
            if (filteredData?.result?.data == null || filteredData.result.data.Count == 0)
            {
                // 跨线程显示警告
                this.Invoke(new Action(() =>
                {
                    string selectedHour = comboBoxEdithour.EditValue?.ToString() ?? "未知";
                    string selectedPeriod = comboBoxEdit1.EditValue?.ToString() ?? "未知";
                   // MessageBox.Show($"在选择的时间段（{selectedHour} {selectedPeriod}）内没有找到数据。\n请尝试选择其他时间或期数。");
                }));
                return false;
            }
            return true;
        }
        private void buttontiaozhuan_Click(object sender, EventArgs e)
        {
            try
            {
                isreal = false;
                timer1.Stop();

                // 新版本：一行代码搞定
                Shujucaiji filteredData = GetFilteredDataFromUI();

                if (ValidateAndShowFilteredDataInfo(filteredData, true))
                {
                    _filteredDataSource = filteredData;
                    _useFilteredData = true;
                    backgroundWorker1.RunWorkerAsync();
                }
                else
                {
                  //  MessageBox.Show("未获取到数据，请检查日期是否正确或网络连接。");
                }
            }
            catch (Exception ex)
            {
              //  MessageBox.Show($"数据加载失败：{ex.Message}");
            }





        }


        /// <summary>
        /// 根据选择的小时和期数过滤数据
        /// </summary>
        /// <param name="originalData">原始数据</param>
        /// <returns>过滤后的数据</returns>
        private Shujucaiji FilterDataByHourAndPeriod(Shujucaiji originalData)
        {
            try
            {
                // ★★★ 首先检查数据是否有效 ★★★
                if (originalData?.result?.data == null || originalData.result.data.Count == 0)
                {
                    return originalData;
                }

                // ★★★ 获取UI控件的选择值（需要跨线程调用） ★★★
                string selectedHour = "";
                string selectedPeriod = "";

                // 跨线程获取控件值
                this.Invoke(new Action(() =>
                {
                    selectedHour = comboBoxEdithour.EditValue?.ToString() ?? $"{DateTime.Now.Hour}时";
                    selectedPeriod = comboBoxEdit1.EditValue?.ToString() ?? "全部";
                }));

                // 解析小时
                int targetHour = int.Parse(selectedHour.Replace("时", ""));

                // 解析期数
                int maxPeriod;
                if (selectedPeriod == "全部")
                {
                    maxPeriod = 48; // 一小时最多48期
                }
                else
                {
                    maxPeriod = int.Parse(selectedPeriod.Replace("期", ""));
                }

                // ★★★ 按小时过滤数据 ★★★
                var hourFilteredData = originalData.result.data
                    .Where(x =>
                    {
                        if (!string.IsNullOrEmpty(x.preDrawTime))
                        {
                            try
                            {
                                DateTime drawTime = DateTime.ParseExact(x.preDrawTime, "yyyy-MM-dd HH:mm:ss", null);
                                return drawTime.Hour == targetHour;
                            }
                            catch
                            {
                                return false;
                            }
                        }
                        return false;
                    })
                    .OrderByDescending(x => x.preDrawIssue) // 按期号倒序，最新的在前
                    .Take(maxPeriod) // 取前N期
                    .OrderBy(x => x.preDrawIssue) // 重新正序排列用于分析
                    .ToList();

                // ★★★ 创建过滤后的数据对象 ★★★
                Shujucaiji filteredData = new Shujucaiji();
                filteredData.result = new Result();
                filteredData.result.data = hourFilteredData;

                // ★★★ 调试信息 ★★★
                System.Diagnostics.Debug.WriteLine($"原始数据：{originalData.result.data.Count}条");
                System.Diagnostics.Debug.WriteLine($"过滤后数据：{hourFilteredData.Count}条（{targetHour}时，前{maxPeriod}期）");

                return filteredData;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"过滤数据时出错：{ex.Message}");
                // 如果过滤失败，返回原始数据
                return originalData;
            }
        }


        /// <summary>
        /// 获取数据分析的基准小时
        /// </summary>
        /// <param name="数据采集对象">要分析的数据对象</param>
        /// <returns>分析基准小时（0-23）</returns>
        private int GetAnalysisHour(Shujucaiji 数据采集对象)
        {
            try
            {
                // ★★★ 检查数据是否有效 ★★★
                if (数据采集对象?.result?.data == null || 数据采集对象.result.data.Count == 0)
                {
                    System.Diagnostics.Debug.WriteLine("数据为空，使用系统当前小时");
                    return DateTime.Now.Hour;
                }

                // ★★★ 从第一条数据中提取小时 ★★★
                var firstData = 数据采集对象.result.data.First();

                if (!string.IsNullOrEmpty(firstData.preDrawTime))
                {
                    if (DateTime.TryParseExact(firstData.preDrawTime, "yyyy-MM-dd HH:mm:ss", null,
                        System.Globalization.DateTimeStyles.None, out DateTime drawTime))
                    {
                        int dataHour = drawTime.Hour;
                        System.Diagnostics.Debug.WriteLine($"从数据中获取分析小时: {dataHour}时");
                        return dataHour;
                    }
                }

                // ★★★ 如果第一条数据解析失败，尝试其他数据 ★★★
                foreach (var 数据项 in 数据采集对象.result.data.Take(5)) // 只检查前5条避免性能问题
                {
                    if (!string.IsNullOrEmpty(数据项.preDrawTime))
                    {
                        if (DateTime.TryParseExact(数据项.preDrawTime, "yyyy-MM-dd HH:mm:ss", null,
                            System.Globalization.DateTimeStyles.None, out DateTime drawTime))
                        {
                            int dataHour = drawTime.Hour;
                            System.Diagnostics.Debug.WriteLine($"从备用数据中获取分析小时: {dataHour}时");
                            return dataHour;
                        }
                    }
                }

                // ★★★ 所有数据都无法解析，回退到系统当前小时 ★★★
                System.Diagnostics.Debug.WriteLine("无法从数据中获取小时，使用系统当前小时");
                return DateTime.Now.Hour;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"GetAnalysisHour出错: {ex.Message}，使用系统当前小时");
                return DateTime.Now.Hour;
            }
        }

        /// <summary>
        /// 根据用户选择的期数清除相应的Band列
        /// </summary>
        /// <param name="bandedGridView">网格视图</param>
        /// <param name="selectedPeriods">用户选择的期数</param>
        public void ClearFutureCellsBasedOnSelectedPeriod(DevExpress.XtraGrid.Views.BandedGrid.BandedGridView bandedGridView, int selectedPeriods)
        {
            try
            {
                // 定义各 Band 对应的期数范围
                int[] bandPeriodRanges = { 0, 12, 24, 36, 48 };

                // 根据选择的期数确定应该显示到哪个范围
                int maxRangeIndex = 0;

                if (selectedPeriods <= 12)
                {
                    maxRangeIndex = 1; // 只显示到12期
                }
                else if (selectedPeriods <= 24)
                {
                    maxRangeIndex = 2; // 显示到24期
                }
                else if (selectedPeriods <= 36)
                {
                    maxRangeIndex = 3; // 显示到36期
                }
                else
                {
                    maxRangeIndex = 4; // 显示到48期
                }

                // 清除超出范围的 Band 下的所有单元格
                // 注意：这里从 maxRangeIndex + 1 开始清除，因为要保留"总频次"和"当前时"
                for (int i = maxRangeIndex + 1; i < bandedGridView.Bands.Count; i++)
                {
                    foreach (DevExpress.XtraGrid.Views.BandedGrid.BandedGridColumn col in bandedGridView.Bands[i].Columns)
                    {
                        for (int rowHandle = 0; rowHandle < bandedGridView.RowCount; rowHandle++)
                        {
                            bandedGridView.SetRowCellValue(rowHandle, col, "");
                        }
                    }
                }

                System.Diagnostics.Debug.WriteLine($"根据选择期数 {selectedPeriods} 清除了Band索引 {maxRangeIndex + 1} 之后的所有列");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"ClearFutureCellsBasedOnSelectedPeriod出错: {ex.Message}");
            }
        }


        /// <summary>
        /// 专门为gridControl3 (12期分组) 清除期数的函数
        /// </summary>
        /// <param name="bandedGridView">12期分组的网格视图</param>
        /// <param name="selectedPeriods">用户选择的期数</param>
        public void ClearFutureCellsFor12PeriodGrid(DevExpress.XtraGrid.Views.BandedGrid.BandedGridView bandedGridView, int selectedPeriods)
        {
            try
            {
                // gridControl3的Band结构：
                // Band 0: 总频次, Band 1: 当前时, Band 2: 12期, Band 3: 24期, Band 4: 36期, Band 5: 48期

                int startClearIndex = 0;

                if (selectedPeriods <= 12)
                {
                    // 选择1-12期：保留总频次+当前时+12期，清除24期、36期、48期
                    startClearIndex = 3; // 从Band 3 (24期) 开始清除
                }
                else if (selectedPeriods <= 24)
                {
                    // 选择13-24期：保留总频次+当前时+12期+24期，清除36期、48期
                    startClearIndex = 4; // 从Band 4 (36期) 开始清除
                }
                else if (selectedPeriods <= 36)
                {
                    // 选择25-36期：保留总频次+当前时+12期+24期+36期，清除48期
                    startClearIndex = 5; // 从Band 5 (48期) 开始清除
                }
                else
                {
                    // 选择37-48期：保留所有
                    startClearIndex = bandedGridView.Bands.Count; // 不清除任何Band
                }

                // 执行清除
                for (int i = startClearIndex; i < bandedGridView.Bands.Count; i++)
                {
                    foreach (DevExpress.XtraGrid.Views.BandedGrid.BandedGridColumn col in bandedGridView.Bands[i].Columns)
                    {
                        for (int rowHandle = 0; rowHandle < bandedGridView.RowCount; rowHandle++)
                        {
                            bandedGridView.SetRowCellValue(rowHandle, col, "");
                        }
                    }
                }

                System.Diagnostics.Debug.WriteLine($"12期网格：选择{selectedPeriods}期，从Band {startClearIndex}开始清除");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"ClearFutureCellsFor12PeriodGrid出错: {ex.Message}");
            }
        }

        /// <summary>
        /// 专门为gridControl4 (6期分组) 清除期数的函数
        /// </summary>
        /// <param name="bandedGridView">6期分组的网格视图</param>
        /// <param name="selectedPeriods">用户选择的期数</param>
        public void ClearFutureCellsFor6PeriodGrid(DevExpress.XtraGrid.Views.BandedGrid.BandedGridView bandedGridView, int selectedPeriods)
        {
            try
            {
                // gridControl4的Band结构：
                // Band 0: 6期, Band 1: 12期, Band 2: 18期, Band 3: 24期, Band 4: 30期, Band 5: 36期, Band 6: 42期, Band 7: 48期

                int startClearIndex = 0;

                if (selectedPeriods <= 6)
                {
                    // 选择1-6期：只保留6期，清除12期及以后
                    startClearIndex = 1; // 从Band 1 (12期) 开始清除
                }
                else if (selectedPeriods <= 12)
                {
                    // 选择7-12期：保留6期+12期，清除18期及以后
                    startClearIndex = 2; // 从Band 2 (18期) 开始清除
                }
                else if (selectedPeriods <= 18)
                {
                    // 选择13-18期：保留6期+12期+18期，清除24期及以后
                    startClearIndex = 3; // 从Band 3 (24期) 开始清除
                }
                else if (selectedPeriods <= 24)
                {
                    // 选择19-24期：保留到24期，清除30期及以后
                    startClearIndex = 4; // 从Band 4 (30期) 开始清除
                }
                else if (selectedPeriods <= 30)
                {
                    // 选择25-30期：保留到30期，清除36期及以后
                    startClearIndex = 5; // 从Band 5 (36期) 开始清除
                }
                else if (selectedPeriods <= 36)
                {
                    // 选择31-36期：保留到36期，清除42期及以后
                    startClearIndex = 6; // 从Band 6 (42期) 开始清除
                }
                else if (selectedPeriods <= 42)
                {
                    // 选择37-42期：保留到42期，清除48期
                    startClearIndex = 7; // 从Band 7 (48期) 开始清除
                }
                else
                {
                    // 选择43-48期：保留所有
                    startClearIndex = bandedGridView.Bands.Count; // 不清除任何Band
                }

                // 执行清除
                for (int i = startClearIndex; i < bandedGridView.Bands.Count; i++)
                {
                    foreach (DevExpress.XtraGrid.Views.BandedGrid.BandedGridColumn col in bandedGridView.Bands[i].Columns)
                    {
                        for (int rowHandle = 0; rowHandle < bandedGridView.RowCount; rowHandle++)
                        {
                            bandedGridView.SetRowCellValue(rowHandle, col, "");
                        }
                    }
                }

                System.Diagnostics.Debug.WriteLine($"6期网格：选择{selectedPeriods}期，从Band {startClearIndex}开始清除");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"ClearFutureCellsFor6PeriodGrid出错: {ex.Message}");
            }
        }

        /// <summary>
        /// 从UI控件获取用户选择的期数
        /// </summary>
        /// <returns>用户选择的期数</returns>
        private int GetSelectedPeriodFromUI()
        {
            try
            {
                string selectedValue = comboBoxEdit1.EditValue?.ToString() ?? "全部";

                if (selectedValue == "全部")
                {
                    return 48; // 全部期数
                }
                else
                {
                    return int.Parse(selectedValue.Replace("期", ""));
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"获取选择期数出错: {ex.Message}");
                return 48; // 默认返回全部
            }
        }



        private void buttonRealTime_Click(object sender, EventArgs e)
        {
            try
            {
                // ★★★ 1. 先停止定时器，避免冲突 ★★★
                timer1.Stop();

                // ★★★ 2. 快速验证实时数据连通性 ★★★
                Shujucaiji testData = GetRealtimeData();
                if (testData?.result?.data == null || testData.result.data.Count == 0)
                {
                   
                    return;
                }

                // ★★★ 3. 切换到实时模式 ★★★
                isreal = true;
                _useFilteredData = false;
                _filteredDataSource = null;

                // ★★★ 4. 重置UI控件到默认状态（推荐方式） ★★★
                // 方式1：重置为默认值而不是清空
                this.comboBoxEdit1.EditValue = "全部";  // 或者您希望的默认值
                this.comboBoxEdithour.EditValue = $"{DateTime.Now.Hour}时";  // 当前小时

                // 方式2：如果您确实想清空，使用EditValue而不是Text
                // this.comboBoxEdit1.EditValue = null;
                // this.comboBoxEdithour.EditValue = null;

                // ★★★ 5. 重置日期选择器到当前日期 ★★★
                this.dateTimePicker1.Value = DateTime.Now.Date;

                // ★★★ 6. 更新按钮状态（可选） ★★★
                // this.buttonRealTime.Enabled = false;  // 禁用实时按钮
                // this.buttontiaozhuan.Enabled = true;   // 启用历史数据按钮

                // ★★★ 7. 重新启动定时器 ★★★
                timer1.Start();

                // ★★★ 8. 立即刷新数据 ★★★
                if (!backgroundWorker1.IsBusy)
                {
                    backgroundWorker1.RunWorkerAsync();
                }


                // ★★★ 10. 调试信息 ★★★
                System.Diagnostics.Debug.WriteLine($"已切换到实时模式，数据条数：{testData.result.data.Count}");
            }
            catch (Exception ex)
            {
                // ★★★ 11. 错误处理：确保定时器状态正确 ★★★
                timer1.Stop();
                isreal = false;

                System.Diagnostics.Debug.WriteLine($"实时模式切换失败: {ex.Message}");
            }
        }

        // ★★★ 可选：添加状态检查方法 ★★★
        private bool IsInRealTimeMode()
        {
            return isreal && !_useFilteredData && timer1.Enabled;
        }

        // ★★★ 可选：添加模式状态显示 ★★★
        private void UpdateModeStatus()
        {
            if (IsInRealTimeMode())
            {
                // 更新状态栏或标签显示当前模式
                // this.labelModeStatus.Text = "实时模式";
                // this.labelModeStatus.ForeColor = Color.Green;
            }
            else
            {
                // this.labelModeStatus.Text = "历史模式"; 
                // this.labelModeStatus.ForeColor = Color.Blue;
            }
        }


    }
}
