// The text of a textarea as bytes, which the circuit takes in chunks.
export function read(textarea) {
    return new TextEncoder().encode(textarea.value);
}
