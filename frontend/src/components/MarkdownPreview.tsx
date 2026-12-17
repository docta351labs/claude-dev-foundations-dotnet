import React from "react";

interface Props {
  content: string;
  frontmatterLabel?: string;
}

interface FrontmatterEntry {
  key: string;
  value: string;
  nested?: boolean;
}

function splitFrontmatter(raw: string): { frontmatter: FrontmatterEntry[]; body: string } {
  const normalized = raw.replace(/\r\n/g, "\n");
  const match = normalized.match(/^---\n([\s\S]*?)\n---\n?([\s\S]*)$/);
  if (!match) {
    return { frontmatter: [], body: normalized };
  }

  const entries: FrontmatterEntry[] = [];
  for (const line of match[1].split("\n")) {
    if (!line.trim() || line.trim().startsWith("#")) continue;
    const isNested = line.length > 0 && /^\s/.test(line);
    const trimmed = line.trim();
    const colonIdx = trimmed.indexOf(":");
    if (colonIdx <= 0) continue;
    entries.push({
      key: trimmed.slice(0, colonIdx).trim(),
      value: trimmed.slice(colonIdx + 1).trim(),
      nested: isNested
    });
  }

  return { frontmatter: entries, body: match[2] };
}

function isSafeHref(href: string): boolean {
  const lower = href.trim().toLowerCase();
  if (lower.startsWith("http://") || lower.startsWith("https://")) return true;
  if (!lower.includes(":") && !lower.startsWith("//")) return true;
  return false;
}

function renderInline(text: string, keyPrefix: string): React.ReactNode[] {
  const nodes: React.ReactNode[] = [];
  const tokenRegex = /(`[^`]+`|\*\*[^*]+\*\*|\*[^*\n]+\*|\[[^\]]+\]\([^)]+\)|\$N\$)/g;
  let lastIndex = 0;
  let match: RegExpExecArray | null;
  let idx = 0;

  while ((match = tokenRegex.exec(text)) !== null) {
    if (match.index > lastIndex) {
      nodes.push(text.slice(lastIndex, match.index));
    }

    const token = match[0];
    const key = `${keyPrefix}-${idx++}`;

    if (token.startsWith("`") && token.endsWith("`")) {
      nodes.push(<code key={key}>{token.slice(1, -1)}</code>);
    } else if (token.startsWith("**") && token.endsWith("**")) {
      nodes.push(<strong key={key}>{renderInline(token.slice(2, -2), `${key}-b`)}</strong>);
    } else if (token.startsWith("*") && token.endsWith("*")) {
      nodes.push(<em key={key}>{renderInline(token.slice(1, -1), `${key}-i`)}</em>);
    } else if (token === "$N$") {
      nodes.push(<em key={key}>N</em>);
    } else if (token.startsWith("[")) {
      const linkMatch = token.match(/^\[([^\]]+)\]\(([^)]+)\)$/);
      if (linkMatch && isSafeHref(linkMatch[2])) {
        const external = /^https?:\/\//i.test(linkMatch[2]);
        nodes.push(
          <a
            key={key}
            href={linkMatch[2]}
            target={external ? "_blank" : undefined}
            rel={external ? "noreferrer noopener" : undefined}
          >
            {renderInline(linkMatch[1], `${key}-a`)}
          </a>
        );
      } else {
        nodes.push(token);
      }
    }

    lastIndex = tokenRegex.lastIndex;
  }

  if (lastIndex < text.length) {
    nodes.push(text.slice(lastIndex));
  }

  return nodes;
}

interface ListItemNode {
  text: string;
  children: ListItemNode[];
}

function parseListBlock(
  lines: string[],
  startIndex: number,
  ordered: boolean,
  baseIndent: number
): { items: ListItemNode[]; nextIndex: number } {
  const items: ListItemNode[] = [];
  let i = startIndex;

  while (i < lines.length) {
    const line = lines[i];
    if (!line.trim()) {
      break;
    }

    const indent = line.length - line.trimStart().length;
    const trimmed = line.trim();
    const match = ordered ? trimmed.match(/^\d+\.\s+(.*)$/) : trimmed.match(/^[-*]\s+(.*)$/);

    if (!match) {
      if (indent > baseIndent && items.length > 0) {
        // Continuation line belonging to previous item
        items[items.length - 1].text += ` ${trimmed}`;
        i++;
        continue;
      }
      break;
    }

    if (indent < baseIndent) {
      break;
    }

    if (indent > baseIndent && items.length > 0) {
      const subOrdered = /^\d+\.\s+/.test(trimmed);
      const sub = parseListBlock(lines, i, subOrdered, indent);
      items[items.length - 1].children.push(...sub.items);
      i = sub.nextIndex;
      continue;
    }

    items.push({ text: match[1], children: [] });
    i++;
  }

  return { items, nextIndex: i };
}

function renderListItems(items: ListItemNode[], ordered: boolean, keyPrefix: string): React.ReactNode {
  const Tag = ordered ? "ol" : "ul";
  return (
    <Tag key={keyPrefix}>
      {items.map((item, idx) => (
        <li key={`${keyPrefix}-li-${idx}`}>
          {renderInline(item.text, `${keyPrefix}-li-${idx}`)}
          {item.children.length > 0 &&
            renderListItems(item.children, false, `${keyPrefix}-sub-${idx}`)}
        </li>
      ))}
    </Tag>
  );
}

function parseTableCells(row: string): string[] {
  const trimmed = row.trim().replace(/^\|/, "").replace(/\|$/, "");
  return trimmed.split("|").map((c) => c.trim());
}

export function MarkdownPreview({ content, frontmatterLabel = "YAML Frontmatter" }: Props) {
  const { frontmatter, body } = splitFrontmatter(content);
  const lines = body.split("\n");
  const blocks: React.ReactNode[] = [];

  let i = 0;
  let blockKey = 0;

  while (i < lines.length) {
    const line = lines[i];
    const trimmed = line.trim();

    if (!trimmed) {
      i++;
      continue;
    }

    // Fenced code block
    if (trimmed.startsWith("```")) {
      const langTag = trimmed.slice(3).trim();
      const codeLines: string[] = [];
      i++;
      while (i < lines.length && !lines[i].trim().startsWith("```")) {
        codeLines.push(lines[i]);
        i++;
      }
      if (i < lines.length) i++;
      blocks.push(
        <div className="md-code-block" key={`code-${blockKey++}`}>
          {langTag && <div className="md-code-lang">{langTag}</div>}
          <pre>
            <code>{codeLines.join("\n")}</code>
          </pre>
        </div>
      );
      continue;
    }

    // Horizontal rule
    if (/^(-{3,}|\*{3,}|_{3,})$/.test(trimmed)) {
      blocks.push(<hr key={`hr-${blockKey++}`} />);
      i++;
      continue;
    }

    // Headings
    const headingMatch = trimmed.match(/^(#{1,4})\s+(.*)$/);
    if (headingMatch) {
      const level = headingMatch[1].length;
      const text = headingMatch[2];
      const key = `h-${blockKey++}`;
      const rendered = renderInline(text, key);
      if (level === 1) blocks.push(<h1 key={key}>{rendered}</h1>);
      else if (level === 2) blocks.push(<h2 key={key}>{rendered}</h2>);
      else if (level === 3) blocks.push(<h3 key={key}>{rendered}</h3>);
      else blocks.push(<h4 key={key}>{rendered}</h4>);
      i++;
      continue;
    }

    // Blockquote
    if (trimmed.startsWith(">")) {
      const quoteLines: string[] = [];
      while (i < lines.length && lines[i].trim().startsWith(">")) {
        quoteLines.push(lines[i].trim().replace(/^>\s?/, ""));
        i++;
      }
      const key = `bq-${blockKey++}`;
      blocks.push(
        <blockquote key={key}>
          {renderInline(quoteLines.join(" "), key)}
        </blockquote>
      );
      continue;
    }

    // Markdown table
    if (
      trimmed.includes("|") &&
      i + 1 < lines.length &&
      /^\|?[\s:-]+\|[\s|:-]*$/.test(lines[i + 1].trim())
    ) {
      const headers = parseTableCells(trimmed);
      i += 2;
      const rows: string[][] = [];
      while (i < lines.length && lines[i].trim().includes("|") && lines[i].trim() !== "") {
        rows.push(parseTableCells(lines[i]));
        i++;
      }
      const key = `tbl-${blockKey++}`;
      blocks.push(
        <div className="md-table-wrap" key={key}>
          <table>
            <thead>
              <tr>
                {headers.map((h, hIdx) => (
                  <th key={`${key}-th-${hIdx}`}>{renderInline(h, `${key}-th-${hIdx}`)}</th>
                ))}
              </tr>
            </thead>
            <tbody>
              {rows.map((row, rIdx) => (
                <tr key={`${key}-tr-${rIdx}`}>
                  {headers.map((_, cIdx) => (
                    <td key={`${key}-td-${rIdx}-${cIdx}`}>
                      {renderInline(row[cIdx] ?? "", `${key}-td-${rIdx}-${cIdx}`)}
                    </td>
                  ))}
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      );
      continue;
    }

    // Lists (ordered or unordered)
    const isOrdered = /^\d+\.\s+/.test(trimmed);
    const isUnordered = /^[-*]\s+/.test(trimmed);
    if (isOrdered || isUnordered) {
      const baseIndent = line.length - line.trimStart().length;
      const { items, nextIndex } = parseListBlock(lines, i, isOrdered, baseIndent);
      blocks.push(renderListItems(items, isOrdered, `list-${blockKey++}`));
      i = nextIndex;
      continue;
    }

    // Paragraph (collect until blank line or next block marker)
    const paraLines: string[] = [];
    while (i < lines.length) {
      const cur = lines[i];
      const curTrimmed = cur.trim();
      if (
        !curTrimmed ||
        curTrimmed.startsWith("```") ||
        /^#{1,4}\s+/.test(curTrimmed) ||
        curTrimmed.startsWith(">") ||
        /^\d+\.\s+/.test(curTrimmed) ||
        /^[-*]\s+/.test(curTrimmed) ||
        /^(-{3,}|\*{3,}|_{3,})$/.test(curTrimmed)
      ) {
        break;
      }
      paraLines.push(curTrimmed);
      i++;
    }
    const key = `p-${blockKey++}`;
    blocks.push(<p key={key}>{renderInline(paraLines.join(" "), key)}</p>);
  }

  return (
    <div className="markdown-preview">
      {frontmatter.length > 0 && (
        <div className="md-frontmatter">
          <div className="md-frontmatter-title">{frontmatterLabel}</div>
          <dl className="md-frontmatter-list">
            {frontmatter.map((entry, idx) => (
              <div
                key={`${entry.key}-${idx}`}
                className={`md-frontmatter-row ${entry.nested ? "nested" : ""}`}
              >
                <dt>{entry.key}</dt>
                <dd>{entry.value || "—"}</dd>
              </div>
            ))}
          </dl>
        </div>
      )}
      {blocks}
    </div>
  );
}
