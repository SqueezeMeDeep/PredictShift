// Windows x64 / OBS 33. The dock is owned by the OBS frontend.
#ifndef WIN32_LEAN_AND_MEAN
#define WIN32_LEAN_AND_MEAN
#endif
#ifndef NOMINMAX
#define NOMINMAX
#endif
#include <windows.h>
#include <metahost.h>
#include <QtWidgets/QDockWidget>
#include <QtWidgets/QLabel>
#include <QtWidgets/QVBoxLayout>
#include <QtCore/QPointer>
#include <QtCore/QSettings>
#include <QtCore/QDir>
#include <QtCore/QFileInfo>
#include <QtCore/QUuid>
#include <QtCore/QCoreApplication>
#include <QtCore/QThread>
#include <memory>
#include <string>
#if defined(__clang__) && __clang_major__ < 20
// OBS's unused inline mul/div helper assumes the MSVC intrinsic exists.
extern "C" unsigned long long _udiv128(unsigned long long,unsigned long long,unsigned long long,unsigned long long*);
#endif
#include <obs-module.h>
#include <obs-frontend-api.h>
#include <browser-panel.hpp>

OBS_DECLARE_MODULE()
MODULE_EXPORT const char *obs_module_name(void) { return "PredictShift"; }
MODULE_EXPORT const char *obs_module_description(void) { return "Twitch predictions and local push-to-talk controls"; }

namespace {
constexpr auto dockId="PredictShift.OBS.Predictions";
constexpr GUID metaClass={0x9280188d,0x0e8e,0x4867,{0xb3,0x0c,0x7f,0xa8,0x38,0x84,0xe8,0xde}};
constexpr GUID runtimeClass={0x90f1a06e,0x7712,0x4762,{0x86,0xb5,0x7a,0x5e,0xba,0x6b,0xdb,0x02}};
QPointer<QWidget> panel;
QPointer<QLabel> note;
QPointer<QDockWidget> dock;
std::unique_ptr<QCef> browser;
ICLRRuntimeHost *runtime=nullptr;
std::wstring assembly;
bool added=false, started=false, ending=false;

template<typename T> struct Ref {
    T *ptr=nullptr;
    ~Ref(){if(ptr)ptr->Release();}
    void **out(){return reinterpret_cast<void **>(&ptr);}
};
void problem(const char *message){
    blog(LOG_ERROR,"[PredictShift] %s",message);
    if(note)note->setText(QString::fromUtf8(message));
}
bool startCLR(){
    // Pin the OS runtime shim for the rest of the process. Never stop a
    // shared CLR on exit, since another OBS module may also be using it.
    HMODULE shim=LoadLibraryExW(L"mscoree.dll",nullptr,LOAD_LIBRARY_SEARCH_SYSTEM32);
    if(!shim)return false;
    using Factory=HRESULT (STDAPICALLTYPE *)(REFCLSID,REFIID,void**);
    auto create=reinterpret_cast<Factory>(GetProcAddress(shim,"CLRCreateInstance"));
    Ref<ICLRMetaHost> meta;
    Ref<ICLRRuntimeInfo> info;
    if(!create || FAILED(create(metaClass,__uuidof(ICLRMetaHost),meta.out())))return false;
    if(FAILED(meta.ptr->GetRuntime(L"v4.0.30319",__uuidof(ICLRRuntimeInfo),info.out())))return false;
    BOOL allowed=FALSE;
    if(FAILED(info.ptr->IsLoadable(&allowed))||!allowed)return false;
    if(FAILED(info.ptr->GetInterface(runtimeClass,__uuidof(ICLRRuntimeHost),reinterpret_cast<void**>(&runtime))))return false;
    return SUCCEEDED(runtime->Start());
}
int invoke(const wchar_t *method,const wchar_t *value){
    if(!runtime)return -1;
    DWORD result=0;
    HRESULT hr=runtime->ExecuteInDefaultAppDomain(assembly.c_str(),L"PredictShift.Plugin",method,value,&result);
    if(FAILED(hr)){
        blog(LOG_ERROR,"[PredictShift] Local runtime invocation failed (0x%08lx)",static_cast<unsigned long>(hr));
        return -1;
    }
    return static_cast<int>(result);
}
bool attach(){
    if(added)return true;
    auto content=std::make_unique<QWidget>();
    content->setMinimumSize(260,200);
    auto layout=new QVBoxLayout(content.get());
    layout->setContentsMargins(0,0,0,0);
    note=new QLabel("Opening PredictShift…",content.get());
    note->setAlignment(Qt::AlignCenter);
    note->setWordWrap(true);
    note->setMargin(14);
    layout->addWidget(note);
    if(!obs_frontend_add_dock_by_id(dockId,"PredictShift",content.get()))return false;
    panel=content.release();
    added=true;
    dock=qobject_cast<QDockWidget*>(panel->parentWidget());
    return true;
}
void ready(){
    if(ending||started||!panel)return;
    // OBS initially hides plugin docks, and restores saved layouts before
    // FINISHED_LOADING. Show just this dock the first time, preserving later choices.
    QSettings prefs(QSettings::IniFormat,QSettings::UserScope,"PredictShift","Dock");
    if(dock&&!prefs.value("introduced",false).toBool()){
        dock->resize(370,492);
        dock->setFloating(false);
        dock->show();
        dock->raise();
        prefs.setValue("introduced",true);
    }
    if(obs_browser_qcef_version()!=3){
        problem("Enable the OBS Browser plugin and restart OBS. PredictShift needs browser panel version 3.");return;
    }
    browser.reset(obs_browser_init_panel());
    if(!browser){problem("OBS Browser could not start. Restart OBS with the Browser plugin enabled.");return;}
    browser->init_browser();
    BPtr<char> path=obs_module_file("PredictShift.Runtime.dll");
    if(!path.Get()){problem("PredictShift is missing a component. Reinstall with OBS closed.");return;}
    assembly=QDir::toNativeSeparators(QFileInfo(QString::fromUtf8(path.Get())).absoluteFilePath()).toStdWString();
    if(!startCLR()){problem("Windows could not start .NET Framework 4.8. Check the Windows installation and restart OBS.");return;}
    const QString key=QUuid::createUuid().toString(QUuid::Id128);
    int port=invoke(L"Start",key.toStdWString().c_str());
    if(port<=0||port>65535){
        problem(port==-2?"Another OBS instance is running PredictShift. Close it and reopen this OBS instance.":"PredictShift could not start. Check .NET Framework 4.8 and access to local app data.");
        return;
    }
    started=true;
    const auto url=QStringLiteral("http://127.0.0.1:%1/#%2").arg(port).arg(key).toStdString();
    auto widget=browser->create_widget(panel.data(),url,nullptr);
    if(!widget){problem("OBS could not create the PredictShift view. Restart OBS.");return;}
    panel->layout()->addWidget(widget);
    if(note)delete note.data();
    widget->show();
    blog(LOG_INFO,"[PredictShift] 0.2.0 dock registered. Local controls ready.");
}
void shutdown(bool frontend){
    if(ending)return;
    ending=true;
    if(started){invoke(L"Stop",L"");started=false;}
    if(frontend&&added&&panel)obs_frontend_remove_dock(dockId);
    added=false;
    browser.reset();
    if(runtime){runtime->Release();runtime=nullptr;}
}
void event(enum obs_frontend_event e,void*){
    try{
        if(e==OBS_FRONTEND_EVENT_FINISHED_LOADING){
            if(!added&&!attach()){blog(LOG_ERROR,"[PredictShift] Duplicate dock ID");return;}
            ready();
        }
        if(e==OBS_FRONTEND_EVENT_EXIT)shutdown(true);
    }catch(...){problem("PredictShift failed to initialize. Restart OBS or reinstall the plugin.");}
}
}
bool obs_module_load(){
    if((obs_get_version()>>24)!=33){blog(LOG_WARNING,"[PredictShift] This build targets OBS 33.");return false;}
    obs_frontend_add_event_callback(event,nullptr);
    try{
        // Register before OBS restores dock positions. All UI creation must
        // run on the GUI thread, with FINISHED_LOADING as the fallback.
        if(QCoreApplication::instance()&&QCoreApplication::instance()->thread()==QThread::currentThread())
            attach();
    }catch(...){blog(LOG_WARNING,"[PredictShift] Waiting for the frontend to finish loading.");}
    return true;
}
void obs_module_unload(){
    if(!ending)obs_frontend_remove_event_callback(event,nullptr);
    shutdown(!ending);
}
