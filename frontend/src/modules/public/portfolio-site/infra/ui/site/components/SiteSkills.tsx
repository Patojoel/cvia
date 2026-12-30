import { reveal } from "./reveal";

export function SiteSkills({
  skills,
  className = "ps-skills",
}: {
  skills: string[];
  className?: string;
}) {
  return (
    <ul className={className}>
      {skills.map((skill, index) => (
        <li key={index} {...reveal(Math.min(index, 8))}>
          {skill}
        </li>
      ))}
    </ul>
  );
}
