// Sequential sparse data for the two original transient light maps, lossless RGBA.
// Record non-empty spans only. An arbitrary frame can be sought after a skipped tick.
struct LightTable {
    static constexpr int N=1456*816;
    static constexpr int slots=672;
    ifstream input;
    U pos[slots+1]{};
    vector<U> row,rgba;
    template<class Generator> void bake(const filesystem::path& path,int a,int b,Generator& gen){
        ofstream out(path,ios::binary);
        out.write((const char*)pos,sizeof pos);
        vector<U> pix(N);
        for(int i=0;i<slots;i++){
            pos[i]=U(out.tellp());
            if(i<a||i>=b)continue;
            memcpy(pix.data(),gen.frame(i/60.f),4*N);
            row.clear();
            int p=0;
            while(p<N){
                while(p<N&&!pix[p])p++;
                if(p==N)break;
                int start=p,last=p;
                for(;p<N&&p<=last+4;p++)if(pix[p])last=p;
                row.push_back(start);row.push_back(last+1-start);
                row.insert(row.end(),pix.begin()+start,pix.begin()+last+1);
            }
            out.write((const char*)row.data(),row.size()*4);
            need(bool(out),"light data write");
        }
        pos[slots]=U(out.tellp());out.seekp(0);out.write((const char*)pos,sizeof pos);
        need(bool(out),"light index");
    }
    void open(const filesystem::path& path){
        input.open(path,ios::binary|ios::ate);
        auto size=input.tellg();input.seekg(0);input.read((char*)pos,sizeof pos);
        need(bool(input)&&pos[0]==sizeof pos&&size==streamoff(pos[slots]),"light data header");
        for(int i=0;i<slots;i++)need(pos[i]<=pos[i+1]&&pos[i+1]-pos[i]<=8*N&&!(pos[i+1]&3),"light index");
        rgba.resize(N);
    }
    // Only the union of this and the preceding lit rows needs an upload.
    // The first upload initializes the whole texture, including if playback seeks.
    int first=0,limit=N,uploadStart=0,uploadEnd=0;
    const U* at(int i){
        size_t n=(pos[i+1]-pos[i])/4;
        row.resize(n);
        if(n){input.seekg(pos[i]);input.read((char*)row.data(),n*4);need(bool(input),"light frame");}
        if(first<limit)fill(rgba.begin()+first,rgba.begin()+limit,0);
        int lo=N,hi=0;
        for(size_t k=0;k<n;){
            need(k+2<=n,"span header");
            U start=row[k++],len=row[k++];
            need(start<N&&len<=N-start&&len<=n-k,"span extent");
            lo=min(lo,int(start));hi=max(hi,int(start+len));
            memcpy(rgba.data()+start,row.data()+k,len*4);k+=len;
        }
        uploadStart=min(first,lo)/1456;
        uploadEnd=(max(limit,hi)+1455)/1456;
        first=lo;limit=hi;
        return rgba.data();
    }
};