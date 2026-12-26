// Writes the rows recorded by recorder_install.cs to the CSV file named in playtest.out (set it with
// script eval before running this), then clears them so the next scenario starts empty.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

var rows = (List<string>)AppDomain.CurrentDomain.GetData("playtest.rows");
var path = (string)AppDomain.CurrentDomain.GetData("playtest.out");
if (rows == null || path == null)
{
    return "nothing to dump: install the recorder and set playtest.out first";
}

const string Header = "frame,realtime,unscaled_dt,time,entity,x,y,z,speed_x,speed_y,rb_vx,rb_vy," +
    "max_speed,arrival_radius,has_target,has_path,has_request,path_index,path_length,target_x,target_y,selected,click";
File.WriteAllLines(path, new[] { Header }.Concat(rows));
int count = rows.Count;
rows.Clear();
return $"{count} rows -> {path}";
