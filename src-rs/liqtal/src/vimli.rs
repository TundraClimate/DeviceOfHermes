pub fn auto_suggest(input: impl AsRef<str>, candidates: &[&str]) -> Option<String> {
    let input = input.as_ref();

    let mut res = None;

    for out in candidates.iter().filter(|c| c.starts_with(input)) {
        if res.is_some() {
            return None;
        }

        res = Some(out.to_string());
    }

    res
}
