#![cfg_attr(not(test), no_std)]
#[cfg(not(test))]
#[panic_handler]
fn panic(_: &core::panic::PanicInfo) -> ! {
    loop {
        core::hint::spin_loop()
    }
}

// Host owns the tab handles. The reducer returns a destination index without exposing host memory.
#[unsafe(no_mangle)]
pub extern "C" fn destination(count: i32, pins: i32, from: i32, to: i32, pinned: i32) -> i32 {
    if count < 1 || pins < 0 || pins > count || from < 0 || from >= count {
        return -1;
    }
    let (lo, hi) = if pinned != 0 {
        (0, pins - 1)
    } else {
        (pins, count - 1)
    };
    if lo > hi {
        return -1;
    }
    to.max(lo).min(hi)
}
#[unsafe(no_mangle)]
pub extern "C" fn next_tab(count: i32, active: i32, closed: i32) -> i32 {
    if count <= 1 {
        return -1;
    }
    if closed < active {
        active - 1
    } else {
        active.min(count - 2)
    }
}
// bits: foreground, pinned, audible, capturing, downloading, exempt, loading, suspended, dirty
#[unsafe(no_mangle)]
pub extern "C" fn should_sleep(
    flags: u32,
    seconds: u32,
    minutes: u32,
    gaming: i32,
    manual: i32,
) -> i32 {
    if flags != 0 {
        return 0;
    }
    (manual != 0
        || (gaming != 0 && seconds >= 30)
        || (minutes > 0 && seconds >= minutes.saturating_mul(60))) as i32
}
#[unsafe(no_mangle)]
pub extern "C" fn blocked(ptr: *const u8, n: usize) -> i32 {
    if ptr.is_null() || n == 0 || n > 253 {
        return 0;
    }
    let h = unsafe { core::slice::from_raw_parts(ptr, n) };
    let domains = &[
        "doubleclick.net",
        "google-analytics.com",
        "googlesyndication.com",
        "googletagmanager.com",
        "googleadservices.com",
        "adnxs.com",
        "scorecardresearch.com",
        "hotjar.com",
        "clarity.ms",
        "connect.facebook.net",
        "ads.reddit.com",
        "pixel.reddit.com",
        "taboola.com",
        "outbrain.com",
        "amazon-adsystem.com",
        "criteo.com",
        "quantserve.com",
        "adsrvr.org",
        "pubmatic.com",
        "rubiconproject.com",
        "ads-twitter.com",
    ];
    for d in domains {
        if h.len() < d.len() {
            continue;
        }
        let offset = h.len() - d.len();
        if offset > 0 && h.get(offset - 1) != Some(&b'.') {
            continue;
        }
        if d.bytes()
            .enumerate()
            .all(|(i, b)| h.get(offset + i) == Some(&b))
        {
            return 1;
        }
    }
    0
}
#[unsafe(no_mangle)]
pub extern "C" fn cpu_percent(ticks: i64, elapsed: i64, cores: i32) -> f64 {
    if ticks < 0 || elapsed <= 0 || cores <= 0 {
        return 0.0;
    }
    ticks as f64 * 100.0 / elapsed as f64 / cores as f64
}
#[test]
fn tabs() {
    assert_eq!(destination(5, 2, 4, 0, 0), 2);
    assert_eq!(destination(5, 2, 0, 4, 1), 1);
    assert_eq!(next_tab(3, 2, 0), 1);
    assert_eq!(next_tab(1, 0, 0), -1)
}
#[test]
fn sleep() {
    for bit in 0..9 {
        assert_eq!(should_sleep(1 << bit, 900, 1, 1, 1), 0)
    }
    assert_eq!(should_sleep(0, 59, 1, 0, 0), 0);
    assert_eq!(should_sleep(0, 60, 1, 0, 0), 1)
}
#[test]
fn shield() {
    for (h, want) in [
        ("a.doubleclick.net", 1),
        ("notdoubleclick.net", 0),
        ("hotjar.com.example", 0),
    ] {
        assert_eq!(blocked(h.as_ptr(), h.len()), want)
    }
}
#[unsafe(no_mangle)] pub static _fltused:i32=0;
