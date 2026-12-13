// test.bat runs the deterministic demo first and optionally the full Ankara pack.
using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Globalization;
using System.Collections.Generic;
using System.Security.Cryptography;
using AgroHarita;

class ProductResultsCheck {
    public static int Main(string[] args){
        Thread.CurrentThread.CurrentCulture=CultureInfo.InvariantCulture;
        Console.OutputEncoding=new System.Text.UTF8Encoding(false);
        try{
            if(args.Length==1&&args[0]=="--demo")Demo();
            else if(args.Length==0&&!TerrainModel.IsDemo)Run();
            else throw new ArgumentException("Tam test için Ankara paketi gerekir.");
            Console.WriteLine("PASS");
            return 0;
        }catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
    static void Check(bool ok,string name){if(!ok)throw new Exception(name);}
    static void Close(double a,double b,string name,double tol=.00001){Check(Math.Abs(a-b)<tol,name+" "+a+" / "+b);}
    static Viewport Pin(TerrainModel m,int i){
        return new Viewport{x=(double)(i%m.region.width)/m.region.width,y=(double)(i/m.region.width)/m.region.height,
            width=1.0/m.region.width,height=1.0/m.region.height,cols=1,rows=1,screenWidth=18,screenHeight=15};
    }
    static void MapCheck(TerrainModel m,int month,bool irrigated,GreenhouseScenario cover,int prefer){
        var v=new Viewport{width=1,height=1,cols=65,rows=49};
        using(var layer=m.Render(v,-1,irrigated,null,true,true,month,null,CancellationToken.None,cover,true,prefer)){
            int domain=0,suitable=0,shared=0,dots=0;
            var weights=new double[m.crops.Length];var totals=new double[m.crops.Length];
            var paints=new int[m.crops.Length];
            for(int y=0;y<v.rows;y++)for(int x=0;x<v.cols;x++){
                int i=(int)((y+.5)/v.rows*m.region.height)*m.region.width+(int)((x+.5)/v.cols*m.region.width);
                if(!m.Inside(i))continue;domain++;
                var ranked=m.RankedAt(i,month,irrigated,null,cover,m.crops.Length);
                int p=y*v.cols+x;
                if(ranked.Length==0){
                    Check(layer.winnerCounts[p]==0&&layer.displayedCrop[p]==0,"no candidate");continue;
                }
                suitable++;
                var winners=ranked.TakeWhile(r=>r.rank==1).ToArray();
                int k=winners.Length==1?winners[0].crop:winners.Any(r=>r.crop==prefer)?prefer:-1;
                foreach(var r in winners){weights[r.crop]+=1.0/winners.Length;totals[r.crop]+=r.period.et*100.0;}
                bool fragile=winners.Length==1&&m.Sensitive(i,month,irrigated,null,cover);
                if(fragile)dots++;
                if(k<0)shared++;else paints[k]++;
                Check(layer.displayedCrop[p]==k+1&&layer.winnerCounts[p]==winners.Length&&layer.fragile[p]==(fragile?1:0),"map/pin agreement");
                int colour=k<0?CropPalette.Shared:m.CropColour(k).ToArgb()&0xffffff;
                if(winners.Length==2&&k<0)colour=m.CropColour(winners[(x+y)%12<6?0:1].crop).ToArgb()&0xffffff;
                else if((winners.Length>1&&(x+y)%6==0)||(fragile&&x%4==0&&y%4==0))colour=CropPalette.Stripe(colour);
                Check(layer.image.GetPixel(x,y).ToArgb()==CropPalette.Opaque(colour).ToArgb(),"colour");
            }
            Check(domain==layer.domain&&domain==suitable+layer.classes[3]+layer.missing+layer.inactive+layer.built+layer.lakes,"domain");
            Check(shared==layer.groupCells&&dots==layer.fragileCells&&paints.Sum()+shared==suitable,"paint conservation");
            for(int k=0;k<weights.Length;k++){
                Close(layer.byCrop[k].shareWeight,weights[k],"weight");
                Close(layer.byCrop[k].seasonEtSum,totals[k],"total ET");
                Check(paints[k]==layer.byCrop[k].painted,"colour count");
            }
        }
    }
    static void Reject(Action action,string expected){
        try{action();}
        catch(InvalidDataException error){
            Check(error.Message.Contains(expected),"unexpected error: "+error.Message);
            return;
        }
        throw new Exception("Invalid input was accepted: "+expected);
    }
    static void PackageChecks(){
        string scratch=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"test-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(scratch);
        try{
            string grid=Path.Combine(scratch,"grids.json");
            File.WriteAllText(grid,"{}");
            Reject(()=>DataPackage.Validate(scratch,false),"terrain");
            string json=File.ReadAllText(Path.Combine(TerrainModel.Data,"grids.json"));
            File.WriteAllText(grid,json);
            Reject(()=>DataPackage.Validate(scratch,false),"Sentetik");
            File.WriteAllText(Path.Combine(scratch,"SYNTHETIC"),"test");
            Reject(()=>DataPackage.Validate(scratch,true),"boundary.json");
            string bounds=Path.Combine(scratch,"boundary.json");
            File.WriteAllText(bounds,"[[[1]]]");
            Reject(()=>DataPackage.Boundary(scratch),"boundary.json");
            File.WriteAllText(Path.Combine(scratch,"worldcover2021.bin.gz"),"test");
            File.WriteAllBytes(Path.Combine(scratch,"terrain.bin"),new byte[]{1});
            Reject(()=>DataPackage.Validate(scratch,true),"terrain.bin");
            File.WriteAllText(grid,"{");
            Reject(()=>DataPackage.Validate(scratch,true),"grids.json");
            File.WriteAllText(grid,@"{""crops"":[]}");
            Reject(()=>DataPackage.Catalogue(grid),"Katalog");
            File.WriteAllText(grid,@"{""../other"":[0,0,0,0,1,3]}");
            Reject(()=>new BuildingSet(grid),"Bina");
            Check(Satellite.ReadTile(grid)==null,"corrupt imagery");
        }finally{
            foreach(string file in Directory.GetFiles(scratch))File.Delete(file);
            Directory.Delete(scratch);
        }
    }
    static void SelectionChecks(TerrainModel m,int site){
        double lat,lon;
        Check(Centre.TryCoordinate("40,0776",90,out lat)&&Centre.TryCoordinate("32.655701",180,out lon)
            &&!Centre.TryCoordinate("91",90,out lat)&&!Centre.TryCoordinate("NaN",90,out lat),"coordinates");
        var all=m.RankedAt(site,-1,true,null,null,m.crops.Length,true);
        var eligible=m.RankedAt(site,-1,true,null,null,m.crops.Length);
        Check(all.Length==m.crops.Length&&all.Length>eligible.Length,"full comparison");
        Check(all.Where(r=>r.period.score>=TerrainModel.RecommendationThreshold).Select(r=>r.crop)
            .SequenceEqual(eligible.Select(r=>r.crop)),"recommendation threshold");
        var dryCover=new GreenhouseScenario(2,80);
        var greenhouseAll=m.RankedAt(site,-1,false,null,dryCover,m.crops.Length,true);
        var greenhouseEligible=m.RankedAt(site,-1,false,null,dryCover,m.crops.Length);
        Check(greenhouseAll.Length==m.crops.Length,"below threshold visible");
        Check(greenhouseAll.Where(x=>x.period.score>=TerrainModel.RecommendationThreshold).Select(x=>x.crop).Take(6).SequenceEqual(greenhouseEligible.Select(x=>x.crop)),"greenhouse threshold");
        for(int month=0;month<12;month++){
            var scores=m.RankedAt(site,month,true,null,null,m.crops.Length,true);
            Check(scores.Length==Enumerable.Range(0,m.crops.Length).Count(k=>m.MonthScore(site,k,month,true,null).HasValue),
                "monthly active entries");
        }
        int first=eligible[0].crop;
        m.SetMaximum(site,first,null,null,4300);
        for(int month=0;month<12;month++){
            var rows=m.RankedAt(site,month,true,null,null,m.crops.Length,true);
            foreach(var row in rows.Where(v=>v.crop==first))Close(row.seasonKgDa,4300,"monthly view keeps seasonal kg/da");
        }
        m.SetMaximum(site,first,null,null,0);
        var scene=new ParcelScene{lat=m.Lat(site),lon=m.Lon(site),crop=m.crops[first].id,width=32,depth=32,synthetic=false};
        Reject(()=>scene.Validate(m),"gerçek");
        scene.synthetic=true;
        var buildings=new BuildingSet(Path.Combine(TerrainModel.Data,"buildings","index.json"));
        Check(!buildings.HasRecords,"no real buildings in demo");
        scene.objects.Add(new ParcelObject{shape="box",width=5,depth=5,height=3});
        var parcel=MicroModel.Run(m,buildings,scene,CancellationToken.None);
        Close(parcel.infiltrated+parcel.retained+parcel.exported+parcel.unresolved,scene.width*scene.depth*scene.rain,"demo storm",.01);
        Check(parcel.planted>0&&parcel.planted<scene.width*scene.depth,"roof exclusion");
        Console.WriteLine("Package, coordinates, comparison, 12 months, 3D parcel: OK");
    }
    static void ScientificChecks(TerrainModel m,int site){
        var a=new Result{score=40,thermal=.4,water=.9,soil=.9,topo=1};
        var b=new Result{score=40,thermal=.4,water=.5,soil=.5,topo=1};
        Check(ScientificScenarios.Compare(a,b)>0&&ScientificScenarios.Compare(a,a)==0,"secondary ranking");
        int k=0;
        var open=m.WaterBudget(site,k,true);
        var shade=m.WaterBudget(site,k,true,null,0,0,.5);
        Close(shade.demand/open.demand,ScientificScenarios.ShadedDemand(.5),"shade demand");
        Close(shade.Residual,0,"shade balance");
        var roof100=m.WaterBudget(site,k,true,new GreenhouseScenario(0,100));
        var roof50=m.WaterBudget(site,k,true,new GreenhouseScenario(0,50));
        Close(roof50.demand/roof100.demand,ScientificScenarios.ShadedDemand(.5),"greenhouse light demand");
        Close(roof50.shortwave/roof100.shortwave,.5,"greenhouse shortwave");
        Close(roof50.Residual,0,"greenhouse conservation");
        Close(roof50.ET,1,"greenhouse irrigation");
        var rng=new Random(13);double xy=0,xx=0,yy=0,xsum=0,ysum=0;int count=20000;
        for(int n=0;n<count;n++){double x=2*rng.NextDouble()-1,y=ScientificScenarios.CorrelatedUniform(rng,x,-.6);
            xy+=x*y;xx+=x*x;yy+=y*y;xsum+=x;ysum+=y;}
        double rho=(xy-xsum*ysum/count)/Math.Sqrt((xx-xsum*xsum/count)*(yy-ysum*ysum/count));
        Check(Math.Abs(rho+.6)<.04&&Math.Abs(ysum/count)<.03&&Math.Abs(yy/count-1.0/3)<.03,"copula correlation and marginal");
        var cts=new CancellationTokenSource();cts.Cancel();bool cancelled=false;
        try{m.Uncertainty(site,k,false,null,null,32,123,.2,20,.1,1,.1,.1,-.6,cts.Token);}catch(OperationCanceledException){cancelled=true;}
        cts.Dispose();Check(cancelled,"uncertainty cancellation");
        var ledger=new ValidationCoverage();ledger.Record(100,"valid");ledger.Record(400,"et");ledger.Record(200,"data");
        Check(ledger.total==3&&ledger.accepted==1&&ledger.Excluded==2&&ledger.lowEt==1&&ledger.noData==1,"coverage ledger");
        Close(ledger.excludedObservedSum/ledger.Excluded,300,"excluded mean");
        Close(ScientificScenarios.LightWaterYield(1000,1,1,.5),500,"linear limit");
        Close(ScientificScenarios.LightResponse(0,1.5),0,"dark");
        Close(ScientificScenarios.LightResponse(1,1.5),1,"full light");
        Check(ScientificScenarios.LightResponse(.5,2.5)>ScientificScenarios.LightResponse(.5,.75)&&
            ScientificScenarios.LightResponse(.7,1.5)>ScientificScenarios.LightResponse(.5,1.5),"light saturation and monotonicity");
        Close(ScientificScenarios.LightWaterYield(1000,.8,1,.5,1.5),800*ScientificScenarios.LightResponse(.5,1.5),"nonlinear light and water");
        var u=m.Uncertainty(site,k,false,null,null,32,123,.2,20,.1,1,.1,.1);
        var v=m.Uncertainty(site,k,false,null,null,32,123,.2,20,.1,1,.1,.1);
        Close(u.median,v.median,"seed repeatability");Check(u.low<=u.median&&u.median<=u.high,"quantiles");
        var metrics=ScientificScenarios.Metrics(new[]{100.0,200.0},new[]{110.0,180.0});
        Close(metrics.mae,15,"MAE");Close(metrics.rmse,Math.Sqrt(250),"RMSE");Close(metrics.bias,-5,"bias");
        string path=Path.GetTempFileName();
        try{
            using(var writer=new StreamWriter(path)){
                writer.WriteLine("date,temp_c,rain_mm,et0_mm");
                for(var d=new DateTime(2024,1,1);d<new DateTime(2026,1,1);d=d.AddDays(1))
                    writer.WriteLine(d.ToString("yyyy-MM-dd")+",15,1,3");
            }
            var weather=SeasonWeather.Load(path);
            Budget budget;var r=m.WeatherSeason(site,k,true,null,null,weather,2024,out budget);
            Close(budget.ET,1,"daily full irrigation");Close(budget.Residual,0,"daily conservation");
            Check(r.score>=0&&r.score<=100,"daily score");
            Close(budget.precip,m.Length(k),"daily forcing rain");
            var old=m.waterSettings;var plant=m.crops[k];var oldBase=plant.gdd_base_c;var oldTarget=plant.gdd_target;
            try{
                if(CropPhenology.Supports(plant)){
                    plant.gdd_base_c=0;plant.gdd_target=50;
                    m.waterSettings=new WaterSettings(old.awc,old.initial,old.storms,true);
                    var early=m.WeatherSeason(site,k,true,null,null,weather,2024,out budget);
                    Check(budget.seasonDays==4&&budget.completion==1&&early.completion==1,"observed early maturity");
                    Close(budget.precip,4,"early season precipitation");Close(budget.Residual,0,"early season conservation");
                    plant.gdd_target=10000;
                    var late=m.WeatherSeason(site,k,true,null,null,weather,2024,out budget);
                    Check(budget.seasonDays==m.Length(k)&&late.completion<1,"observed incomplete maturity");
                    Check(late.score<=100*late.completion+1e-4,"completion caps score");
                    m.SetMaximum(site,k,null,null,500);
                    Check(double.IsNaN(m.KgDa(site,k,null,null,late)),"no yield for incomplete maturity");
                    m.SetMaximum(site,k,null,null,0);Close(budget.Residual,0,"incomplete season conservation");
                }
            }finally{plant.gdd_base_c=oldBase;plant.gdd_target=oldTarget;m.waterSettings=old;}
            File.WriteAllText(path,"timestamp,temp_c,rain_mm,et0_mm\n2024-01-01T00:00,15,1,0.1\n");
            Reject(()=>SeasonWeather.Load(path),"24");
            using(var writer=new StreamWriter(path)){
                writer.WriteLine("timestamp,temp_c,rain_mm,et0_mm");
                for(int hour=0;hour<24;hour++)writer.WriteLine("2024-01-01T"+hour.ToString("00")+":00,15,0.1,0.2");
            }
            var h=SeasonWeather.Load(path).At(new DateTime(2024,1,1));
            Close(h.rain,2.4,"hourly sum rain");Close(h.et0,4.8,"hourly sum ET0");
        }finally{File.Delete(path);}
        Console.WriteLine("Scientific scenario, uncertainty, ranking, weather, validation metrics: OK");
    }
    static void GrowthChecks(TerrainModel m,int site){
        var soil=new HydraulicSoil(.28,.12,.43,12);
        Close(soil.Available(1),160,"hydraulic AWC");
        Close(soil.Infiltration(30,2),24,"conductivity limit");
        var opt=new GrowthOptions(5,1200,.2,4,soil);
        var a=m.GrowthSeason(site,0,false,null,null,opt);
        Check(a.days>0&&a.finalDepth>=a.initialDepth&&a.progress>=0&&a.progress<=1,"root and phenology");
        Close(a.Residual,0,"dynamic root water conservation",1e-7);
        var b=m.GrowthSeason(site,0,true,null,null,opt);
        Close(b.Residual,0,"dynamic irrigated balance",1e-7);
        Close(b.ET,1,"dynamic full irrigation");
        Check(b.actual<=b.demand+1e-8,"ET bounded");
        var g100=m.GrowthSeason(site,0,true,null,new GreenhouseScenario(0,100),opt);
        var g50=m.GrowthSeason(site,0,true,null,new GreenhouseScenario(0,50),opt);
        Close(g50.demand/g100.demand,ScientificScenarios.ShadedDemand(.5),"growth greenhouse ET");
        Close(g50.Residual,0,"growth greenhouse conservation");
        var cold=new GrowthOptions(60,1200,.2,4,soil);
        var c=m.GrowthSeason(site,0,false,null,null,cold);
        Close(c.progress,0,"no growing degrees");
        Close(c.finalDepth,c.initialDepth,"no root growth without heat");
        var old=m.waterSettings;
        try{
            var profile=CropPhenology.ForCrop(m.crops[0]);
            Close(profile.Depth(0),m.crops[0].root_depth_m*profile.initialFraction,"main starting root");
            Close(profile.Depth(profile.target),m.crops[0].root_depth_m,"main mature root");
            var legacy=m.WaterBudget(site,0,true);
            m.waterSettings=new WaterSettings(old.awc,old.initial,old.storms,true);
            var dyn=m.WaterBudget(site,0,true);
            Close(dyn.Residual,0,"main dynamic conservation",1e-7);
            Close(dyn.ET,1,"main dynamic full irrigation");
            Check(dyn.seasonDays>0&&dyn.seasonDays<=m.Length(0)&&dyn.completion>=0&&dyn.completion<=1&&dyn.rootEntry>=0,"main phenology");
            var r=m.Evaluate(site,0,true,null);Close(r.completion,dyn.completion,"score and budget completion",1e-6);
            var ranked=m.RankedAt(site,-1,true,null,null,m.crops.Length,true);
            Close(ranked.Single(x=>x.crop==0).period.score,r.score,"map group and point dynamic parity");
            var monthly=m.RankedAt(site,0,true,null,null,m.crops.Length,true);
            foreach(var item in monthly)Close(item.period.score,m.MonthScore(site,item.crop,0,true,null).Value,"monthly parity");
            int tree=Array.FindIndex(m.crops,x=>x.season_type.StartsWith("perennial_"));
            if(tree>=0){var treeDyn=m.WaterBudget(site,tree,true);m.waterSettings=old;
                Close(treeDyn.demand,m.WaterBudget(site,tree,true).demand,"perennial legacy fallback");
                m.waterSettings=new WaterSettings(old.awc,old.initial,old.storms,true);}
            m.waterSettings=old;Close(legacy.demand,m.WaterBudget(site,0,true).demand,"legacy mode unchanged");
        }finally{m.waterSettings=old;}
        Console.WriteLine("Dynamic phenology and hydraulic soil: OK");
    }
    static void Demo(){
        Check(TerrainModel.IsDemo&&File.Exists(Path.Combine(TerrainModel.Data,"SYNTHETIC")),"demo isolation");
        PackageChecks();
        var m=new TerrainModel();
        using(m.terrain){
            int site=m.grids["terrain"].Cell(40.0776,32.655701);
            SelectionChecks(m,site);
            ScientificChecks(m,site);
            GrowthChecks(m,site);
            SpectralSeries.SelfTest();
            RegionPackages.SelfTest();
            PackageManager.SelfTest();
            Check(m.Available(site,null)&&!m.Available(-1,null),"extent");
            Check(!m.Available(60*m.region.width+135,null),"buildings");
            Check(!m.Available(173,null),"water");
            Check(m.FrostWindow(site,1,365,0)==30&&m.FrostWindow(site,1,365,-50)==0,"frost");
            Check(m.Trace(site).Length>1&&m.Incoming(site)>0,"routing");
            Check(m.RankedAt(site,-1,true,null).Length==6,"shortlist");
            Check(CropPalette.Create(m.crops).Distinct().Count()==m.crops.Length,"palette");
            var gh=new GreenhouseScenario(2,80);
            for(int k=0;k<m.crops.Length;k++)
                foreach(var cover in new GreenhouseScenario[]{null,gh})
                    foreach(bool wet in new[]{false,true}){
                        var budget=m.WaterBudget(site,k,wet,cover);
                        Close(budget.Residual,0,"water conservation");
                        if(wet)Close(budget.ET,1,"irrigation");
                        if(cover!=null)Close(budget.precip,0,"greenhouse rain exclusion");
                        var r=m.Evaluate(site,k,wet,null,cover);
                        Check(r.score>=0&&r.score<=100,"score");
                        Check(double.IsNaN(m.KgDa(site,k,null,cover,r)),"no assumed yield");
                    }
            MapCheck(m,-1,false,null,-1);
            MapCheck(m,6,true,gh,0);
            Console.WriteLine("Demo: {0} crops, 4 scenarios, 2 map comparisons.",m.crops.Length);
        }
    }
    static void RegionCheck(TerrainModel m){
        // Ankara-specific control coordinates and sample checksum are not transferable.
        using(m.terrain){
            var random=new Random(20261206);var seen=new HashSet<int>();
            for(int tries=0;tries<200000&&seen.Count<100;tries++){
                int i=random.Next(m.grids["terrain"].Size);
                if(!m.Inside(i)||m.LandAt(i)!=LandType.Cropland||!m.Available(i,null)||!seen.Add(i))continue;
                Check(m.Contains(m.Lat(i),m.Lon(i)),"provincial terrain mask");
                var b=m.WaterBudget(i,0,false);
                Close(b.Residual,0,"provincial water balance",1e-7);
                var r=m.Evaluate(i,0,false,null);
                Check(r.score>=0&&r.score<=100,"provincial score");
            }
            Check(seen.Count==100,"province needs 100 valid cropland cells");
            Console.WriteLine("Province "+m.package.id+" "+m.package.name+": 100 cropland cells, boundary and water balance.");
        }
    }
    static void AnkaraCoverage(TerrainModel m){
        var t=m.grids["terrain"];
        Check(m.package.IsAnkara&&!TerrainModel.IsDemo&&t.rows==7704&&t.cols==11124,"province grid");
        // District control points, in latitude / longitude order. Built-up centres need no crop score.
        double[,] points={
            {40.138,33.087},{39.956,32.859},{40.015,32.332},{39.554,33.123},{40.168,31.921},
            {40.489,32.475},{39.903,32.858},{40.239,33.032},{39.921,33.230},{39.950,32.676},
            {39.025,33.807},{39.791,32.805},{40.211,32.245},{39.433,32.497},{40.205,32.682},
            {40.097,33.409},{39.980,32.861},{40.470,32.651},{39.929,32.924},{40.186,31.351},
            {39.583,32.148},{40.039,32.900},{39.966,32.578},{38.940,33.539},{39.974,32.805}
        };
        for(int k=0;k<points.GetLength(0);k++){
            int i=t.Cell(points[k,0],points[k,1]);
            Check(m.Inside(i)&&m.Contains(points[k,0],points[k,1]),"district "+k);
            Check(m.Elevation(i)>0&&m.Slope(i)>=0,"terrain "+k);
            for(int month=0;month<12;month++){
                for(int v=0;v<6;v++)Check(!double.IsNaN(m.WeatherAt(v,month,i)),"climate "+k);
                for(int d=0;d<3;d++){
                    double water=m.Moisture(i,d,month);
                    Check(water>=0&&water<=1,"soil moisture "+k);
                }
            }
            Check(m.FrostHits(i,null,-1,0)<=FrostHistory.Years,"frost "+k);
        }
        Check(!m.Inside(t.Cell(40.74,30.86))&&!m.Inside(t.Cell(38.71,31.05)),"adjacent provinces");
        for(int y=0;y<t.rows;y+=199)for(int x=0;x<t.cols;x+=211){
            int i=y*t.cols+x;
            Check(m.Inside(i)==m.Contains(m.Lat(i),m.Lon(i)),"raster/vector agreement");
        }
        int focus=t.Cell(40.0776,32.655701);
        Close(m.Elevation(focus),955.615,"DEM alignment",.001);
        Close(m.Ph(focus),7.2,"SoilGrids pH");
        Close(m.Carbon(focus),16.1,"SoilGrids SOC");
        Check(m.Trace(focus).Length>0&&m.Incoming(focus)>=0,"D8 runoff");
        Check(new BuildingSet(Path.Combine(TerrainModel.Data,"buildings","index.json")).HasRecords,"building index");
        Console.WriteLine("Ankara open data: 25 district controls, 12 months, province mask, DEM, D8 and soil OK.");
    }
    static void Run(){
        const int n=20000,seed=20261206;
        var m=new TerrainModel();var random=new Random(seed);
        if(m.package.study_area){
            Check(!TerrainModel.IsDemo&&m.package.IsAnkara&&m.grids["terrain"].Size==5248800,"Dagyaka extent");
            Check(m.Contains(40.0776,32.655701)&&!m.Contains(39.5,32.655701),"study area boundary");
            Check(new BuildingSet(Path.Combine(TerrainModel.Data,"buildings","index.json")).HasRecords,"Microsoft footprints");
            int areaCentre=m.grids["terrain"].Cell(40.0776,32.655701);
            Close(m.Ph(areaCentre),7.2,"SoilGrids pH units",1e-6);
            Close(m.Carbon(areaCentre),16.1,"SoilGrids organic carbon g/kg",1e-6);
            Close(m.Elevation(areaCentre),955.615,"Dagyaka DEM alignment",.001);
            Check(m.LandAt(areaCentre)==LandType.Built,"Dagyaka WorldCover alignment");
            Check(m.Trace(areaCentre).Length>0&&m.Incoming(areaCentre)>=0,"D8 runoff at Dagyaka");
        }
        if(!m.package.IsAnkara||m.package.study_area){RegionCheck(m);return;}
        if(m.package.open_ankara)AnkaraCoverage(m);
        var seen=new HashSet<int>();var sample=new List<int>();
        var gh=new GreenhouseScenario(2,80);
        var colours=CropPalette.Create(m.crops);
        Check(colours.Distinct().Count()==m.crops.Length&&colours.SequenceEqual(CropPalette.Create(m.crops.Reverse().ToArray()).Reverse()),"palette");
        int centre=m.grids["terrain"].Cell(40.0776,32.655701);
        Check(!m.Available(centre,7)&&m.LandAt(centre)==LandType.Built,"Dağyaka");
        Check(!m.Available(m.grids["terrain"].Cell(38.83972,33.41028),7)&&!m.Available(-1,null),"water and outside");
        Check(TerrainModel.EventRunoff(0,100)==0&&TerrainModel.EventRunoff(35,100)==35,"CN limits");
        Check(TerrainModel.EventRunoff(70,80)>2*TerrainModel.EventRunoff(35,80),"nonlinearity");
        Check(TerrainModel.Response(.18,1.25)==0,"zero response");
        int attempts=0;
        while(sample.Count<n){
            Check(++attempts<=n*500,"Ankara paketi yeterli sayıda geçerli tarla hücresi içermiyor.");
            int i=random.Next(m.region.width*m.region.height);
            if(!m.Inside(i)||m.LandAt(i)!=LandType.Cropland||!seen.Add(i))continue;
            // Original eligibility required all five soil values and a valid TWI.
            if(!m.Available(i,null)||m.SoilAt(i,null).Missing!=SoilEstimate.None||double.IsNaN(m.Twi(i)))continue;
            sample.Add(i);
        }
        byte[] ids=new byte[sample.Count*4];Buffer.BlockCopy(sample.ToArray(),0,ids,0,ids.Length);
        string sampleHash=BitConverter.ToString(SHA256.Create().ComputeHash(ids)).Replace("-","");
        Console.WriteLine("Hücre listesi SHA256 "+sampleHash);
        Check(sampleHash==(m.package.open_ankara?"BC3ED9EF1C06111B3700BAEE1701EA3C6B490DCADB1CD8BFEF6B56BD3AD6215C":
            "59F7F74F8AC586071561318006F2A834F8480F5B3610CF0ED44C1F763EA6B722"),"sample differs from previous audit");
        Console.WriteLine("Tohum {0}, tarla {1}, önceki kuralla puanlanan {2}. Toprak deposu 120 mm/m, ilk doluluk %50, 4 olay/ay.",seed,seen.Count,n);
        int tomato=Array.FindIndex(m.crops,c=>c.id=="tomato");
        int site=sample[0];
        if(m.package.open_ankara){
            var previous=m.waterSettings;
            try{
                m.waterSettings=new WaterSettings(previous.awc,previous.initial,previous.storms,true);
                foreach(int cell in sample.Take(8)){
                    var budget=m.WaterBudget(cell,0,true);
                    Close(budget.Residual,0,"open Ankara dynamic water balance",1e-6);
                    Check(budget.completion>=0&&budget.completion<=1&&budget.seasonDays>0&&budget.seasonDays<=m.Length(0),"open Ankara dynamic season");
                    var point=m.Evaluate(cell,0,true,null);
                    Close(point.completion,budget.completion,"open Ankara dynamic point parity",1e-6);
                }
                Console.WriteLine("Ankara open data: dynamic phenology spot checks OK.");
            }finally{m.waterSettings=previous;}
        }
        Close(TerrainModel.Response(.8,.96),.808,"Ankara maize coefficient");
        Close(TerrainModel.Response(.8,1.25),.75,"FAO maize coefficient");
        Budget trial;
        var test=m.Trial(site,0,false,null,null,m.waterSettings,m.crops[0].ky_seasonal,out trial);
        Close(test.score,m.Evaluate(site,0,false,null).score,"trial base");
        m.Trial(site,0,false,null,null,new WaterSettings(170,75,8),.96,out trial);
        Close(trial.Residual,0,"trial conservation");
        Close(test.score,m.Evaluate(site,0,false,null).score,"trial does not mutate settings");
        foreach(int k in new[]{0,tomato}){
            int from=m.crops[k].sowing_doy,last=(from+m.Length(k)-2)%365+1;
            Check(m.FrostWindow(site,from,last,-2)==m.FrostHits(site,m.crops[k],-1,-2),"stage window");
        }
        Check(m.FrostWindow(site,1,365,0)==m.FrostHits(site,null,-1,0),"calendar year");
        Check(m.FrostWindow(site,32,59,-2)==m.FrostHits(site,null,1,-2),"leap day");
        var buildings=new BuildingSet(Path.Combine(TerrainModel.Data,"buildings","index.json"));
        var scene=new ParcelScene{lat=40.0766667,lon=32.6552778,crop=m.crops[0].id,width=220,depth=220};
        scene.objects.Add(new ParcelObject{shape="box",width=10,depth=10,height=4});
        var parcel=MicroModel.Run(m,buildings,scene,CancellationToken.None);
        Close(parcel.infiltrated+parcel.retained+parcel.exported+parcel.unresolved,scene.width*scene.depth*scene.rain,"3B water conservation",.01);
        Check(parcel.planted>0&&parcel.unresolved>0,"mixed coverage");
        Console.WriteLine("3B, {0} m² karma parsel, 35 mm yağış. Su bakiyesi {1:F6} litre.",scene.width*scene.depth,
            parcel.infiltrated+parcel.retained+parcel.exported+parcel.unresolved-scene.width*scene.depth*scene.rain);
        MapCheck(m,-1,false,null,-1);MapCheck(m,0,false,null,-1);MapCheck(m,6,true,gh,tomato);MapCheck(m,-1,true,gh,-1);
        int cells=0;double worst=0;bool testedMaximum=false,testedTied=false;
        foreach(var cover in new GreenhouseScenario[]{null,gh})foreach(bool wet in new[]{false,true}){
            int eligible=0,ties=0,more6=0,gap1=0,wheat=0,sensitive=0,zeroHigh=0;
            int lost=0,strongLoss=0,pair=0;
            for(int t=0;t<n;t++){
                int i=sample[t];
                var ranked=m.RankedAt(i,-1,wet,null,cover,m.crops.Length);
                Check(ranked.All(r=>r.period.et>0&&r.period.response>0&&r.period.score>=35),"zero crop admitted");
                if(ranked.Length>0){
                    eligible++;
                    int winners=ranked.Count(r=>r.rank==1);
                    if(winners==2&&m.crops[ranked[0].crop].id=="triticale_winter"&&m.crops[ranked[1].crop].id=="wheat_winter")pair++;
                    if(winners>1)ties++;else if(m.Sensitive(i,-1,wet,null,cover))sensitive++;
                    if(winners>6)more6++;
                    if(ranked.Length>1&&ranked[0].period.score-ranked[1].period.score<1)gap1++;
                    if(winners==1&&ranked[0].crop==0)wheat++;
                    if(!testedTied&&winners>1){
                        int max=ranked.Take(winners).Select(r=>m.FrostHits(i,m.crops[r.crop],-1,0)).Where(h=>h!=255).Max();
                        using(var frost=m.Render(Pin(m,i),-1,wet,null,false,false,-1,0,CancellationToken.None,cover))
                            Close(frost.frostPercent,100.0*max/FrostHistory.Years,"tied frost");
                        using(var colour=m.Render(Pin(m,i),-1,wet,null,false,false,-1,null,CancellationToken.None,cover,true))
                            Check(colour.groupCells==1&&colour.image.Width==18&&colour.displayedCrop[0]==0,"expanded neutral tie");
                        testedTied=true;
                    }
                    if(cover==null&&!wet){
                        int[] leaders=ranked.Take(winners).Select(r=>r.crop).ToArray();double ph=m.SoilAt(i,null).ph;
                        foreach(double shift in new double[]{.1,.3}){
                            bool changed=false;
                            foreach(int sign in new[]{1,-1}){
                                var other=m.RankedAt(i,-1,wet,ph+sign*shift,cover,m.crops.Length);
                                if(!other.Any(r=>r.rank==1&&leaders.Contains(r.crop)))changed=true;
                            }
                            if(changed){if(shift==.1)lost++;else strongLoss++;}
                        }
                    }
                }
                for(int k=0;k<m.crops.Length;k++){
                    var r=m.Evaluate(i,k,wet,null,cover);
                    Check(!float.IsNaN(r.score),"nan");
                    if(r.score>=75&&r.response==0)zeroHigh++;
                    if(t%100!=0)continue;
                    var b=m.WaterBudget(i,k,wet,cover);cells++;worst=Math.Max(worst,Math.Abs(b.Residual));
                    Check(b.final>=0&&b.final<=b.capacity&&b.irrigation>=0&&b.drain>=0&&b.runoff>=0,"store constraints");
                    Close(b.ET,r.et,"budget ET");
                    if(cover!=null)Check(b.precip==0&&b.runoff==0,"roof");
                    if(wet)Close(b.ET,1,"full irrigation");
                    if(!wet&&cover==null){
                        var flux=StormScenario.ForCell(35,m.SoilAt(i,null).cn,123,6500,.2,55);
                        Close((flux.local+flux.runon)*6.5+flux.outflow,123+35*6.5,"event budget");
                        var c=m.WaterBudget(i,k,wet,cover,20,flux.local+flux.runon);
                        Close(c.Residual,0,"runon budget");
                        Check(c.ET+1e-10>=b.ET&&c.eventAfter<=c.capacity,"extra water");
                    }
                    if(!testedMaximum&&k==tomato&&wet&&cover==null&&r.score>0){
                        Check(double.IsNaN(m.KgDa(i,k,null,cover,r)),"no forced reference");
                        m.SetMaximum(i,k,null,null,4000);Close(m.KgDa(i,k,null,null,r),4000,"local full");
                        Check(m.Maximum(i+1,k,null,null)==0&&m.Maximum(i,k,null,gh)==0&&m.Maximum(i,k,7,null)==0,"reference scope");
                        Check(double.IsNaN(m.KgDa(i,k,null,null,new Result{score=50,et=.49f,response=.5f})),"extrapolation guard");
                        m.SetMaximum(i,k,null,null,0);testedMaximum=true;
                    }
                }
            }
            Check(zeroHigh==0,"contradictory S1");
            Console.WriteLine("\n{0} / {1}: aday bulunan {2}, eşit birinci {3}, >6 birinci {4}, ilk iki fark <1 {5}, yalnız buğday {6}, tek ve hassas {7}, S1 ve sıfır su yanıtı {8}.",
                cover==null?"Açık tarla":"Sera (+2 C, ışık %80)",wet?"Tam sulama":"Sulamasız",eligible,ties,more6,gap1,wheat,sensitive,zeroHigh);
            if(!wet&&cover==null)Console.WriteLine("En az bir yönde eski birinci kalmayan pH ±0.1: {0}, ±0.3: {1} (başlangıçta adayı olan hücreler).",lost,strongLoss);
            if(pair>0)Console.WriteLine("Buğday ve tritikale ortak birinci: {0}.",pair);
        }
        Check(testedMaximum&&worst<1e-7,"checks"); // exact two-key ties may be absent
        Console.WriteLine("\n{0} sezon su bütçesinde en büyük mutlak bakiye {1:E2} mm.",cells,worst);
        Console.WriteLine("Harita, sıralama, su bütçesi, yerel referans, don takvimi ve eşitlik testleri geçti. Saha doğrulaması yapılmadı.");
    }
}
