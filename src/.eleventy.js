export default function(eleventyConfig) {
  // Ignore cache file from watch to prevent infinite rebuild loop
  eleventyConfig.watchIgnores.add("./_data/nuget-cache.json");
  
  // Set server options
  eleventyConfig.setServerOptions({
    showAllHosts: true
  });
  
  // Copy assets to output
  eleventyConfig.addPassthroughCopy("assets");
  eleventyConfig.addPassthroughCopy({ "assets/images/favicon.ico": "favicon.ico" });
  eleventyConfig.addPassthroughCopy({ "assets/images/icon.png": "icon.png" });
  eleventyConfig.addPassthroughCopy({ ".nojekyll": ".nojekyll" });
  eleventyConfig.addPassthroughCopy({ "robots.txt": "robots.txt" });
  eleventyConfig.addPassthroughCopy({ "CNAME": "CNAME" });
  
  // Add relativePath filter for environment-independent asset paths
  eleventyConfig.addFilter("relativePath", function(path) {
    // Get the current page URL (e.g., "/features/" or "/")
    const pageUrl = this.page?.url || "/";
    
    // One "../" per directory level: "/" -> 0, "/features/" -> 1, "/examples/crawler/" -> 2.
    // A file URL such as "/index.html" sits in its parent directory, so drop the last segment.
    const segments = pageUrl.split("/").filter(Boolean);
    const depth = pageUrl.endsWith("/") ? segments.length : Math.max(segments.length - 1, 0);
    const target = path.startsWith("/") ? path.slice(1) : path;

    return "../".repeat(depth) + target;
  });
  
  // Add filters
  eleventyConfig.addFilter("formatNumber", function(value) {
    if (!value) return "0";
    const num = parseInt(value);
    if (num >= 1000000) return (num / 1000000).toFixed(1) + "M";
    if (num >= 1000) return (num / 1000).toFixed(1) + "K";
    return num.toLocaleString();
  });
  
  eleventyConfig.addFilter("formatDate", function(dateString) {
    if (!dateString) return "";
    const date = new Date(dateString);
    return date.toLocaleDateString("en-US", { 
      year: "numeric", 
      month: "short", 
      day: "numeric" 
    });
  });
  
  eleventyConfig.addFilter("dateISO", function(dateString) {
    if (!dateString) return "";
    const date = new Date(dateString);
    return date.toISOString();
  });
  
  // Return configuration
  return {
    dir: {
      input: ".",
      output: "../docs",
      includes: "_includes",
      data: "_data"
    },
    templateFormats: ["md", "njk", "html"],
    markdownTemplateEngine: "njk",
    htmlTemplateEngine: "njk"
    // No pathPrefix needed - using relative paths for portability
  };
}
