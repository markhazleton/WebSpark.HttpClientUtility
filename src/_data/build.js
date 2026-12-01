// Build-time values available to every template as `build`.
export default function () {
  return {
    year: new Date().getFullYear()
  };
}
