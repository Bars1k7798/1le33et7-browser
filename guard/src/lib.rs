use adblock::{Engine,lists::{FilterSet,ParseOptions},request::Request};
use std::sync::{OnceLock,Mutex};
static RULES: OnceLock<Mutex<Engine>> = OnceLock::new();
unsafe fn read(p:*const u16,n:i32)->Option<String>{
    if p.is_null() || !(1..=65536).contains(&n){return None}
    String::from_utf16(std::slice::from_raw_parts(p,n as usize)).ok()
}
#[no_mangle]
pub unsafe extern "C" fn leet_check(u:*const u16,n:i32,s:*const u16,m:i32,k:*const u16,l:i32,a:*const u16,b:i32)->i32 {
    std::panic::catch_unwind(||{
        let r=Request::new(&read(u,n)?,&read(s,m)?,&read(k,l)?,&read(a,b)?).ok()?;
        let engine=RULES.get_or_init(||{
            let mut rules=FilterSet::new(false);
            rules.add_filter_list(include_str!("../rules.txt").to_owned(),ParseOptions::default());
            Mutex::new(Engine::new_with_filter_set(rules))
        });
        let result=engine.lock().ok()?.check_network_request(&r);
        Some(result.should_block() as i32)
    }).ok().flatten().unwrap_or(-1)
}
