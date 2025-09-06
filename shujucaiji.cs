// http://tool.sufeinet.com/

using System;
using System.Collections.Generic;
using System.Data;

namespace shujucaiji
{
    public class twodt
    {
        public DataTable dt1 = new DataTable();
        public DataTable dttj = new DataTable();
        public DataTable dttjsd = new DataTable();

        public DataTable dttj1=new DataTable();
        public DataTable dttjsd2 = new DataTable();



    }

    public class Datum
    {
        public object preDrawIssue { get; set; }
        public string preDrawTime { get; set; }
        public string preDrawCode { get; set; }
        public int sumNum { get; set; }
        public int sumSingleDouble { get; set; }
        public int sumBigSmall { get; set; }
        public int dragonTiger { get; set; }
        public int firstBigSmall { get; set; }
        public int firstSingleDouble { get; set; }
        public int secondBigSmall { get; set; }
        public int secondSingleDouble { get; set; }
        public int thirdBigSmall { get; set; }
        public int thirdSingleDouble { get; set; }
        public int fourthBigSmall { get; set; }
        public int fourthSingleDouble { get; set; }
        public int fifthBigSmall { get; set; }
        public int fifthSingleDouble { get; set; }
        public int behindThree { get; set; }
        public int betweenThree { get; set; }
        public int lastThree { get; set; }
        public int groupCode { get; set; }
    }

    public class Result
    {
        public int businessCode { get; set; }
        public string message { get; set; }
        public IList<Datum> data { get; set; }
    }

    public class Shujucaiji
    {
        public int errorCode { get; set; }
        public string message { get; set; }
        public Result result { get; set; }
    }

}